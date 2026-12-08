using api.BgWorkers;
using api.Data;
using api.Data.Seeds;
using api.Infrastructure.Authentication;
using api.Infrastructure.ErrorHandling;
using api.Infrastructure.Logging;
using api.Infrastructure.Mcp;
using api.Infrastructure.OpenApi;
using api.Infrastructure.Routing;
using api.Infrastructure.Security;
using api.Infrastructure.Security.Interfaces;
using api.Managers.FamilyMembers;
using api.Managers.FamilyMembers.Interfaces;
using api.Repositories.ApiKeys;
using api.Repositories.ApiKeys.Interfaces;
using api.Repositories.FamilyMembers;
using api.Repositories.FamilyMembers.Interfaces;
using api.Repositories.GlucoseReadings;
using api.Repositories.GlucoseReadings.Interfaces;
using api.Repositories.Logs;
using api.Repositories.Logs.Interfaces;
using api.Services.AiGateway;
using api.Services.AiGateway.Interfaces;
using api.Services.Dexcom;
using api.Services.Dexcom.Interfaces;
using api.Services.Mail;
using api.Services.Mail.Interfaces;
using api.Services.Ollama;
using api.Services.Ollama.Interfaces;
using api.Services.Sms;
using api.Services.Sms.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Protocol;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// Navn og miljø-badge til OpenAPI og Swagger UI (swagger.md)
var apiName = builder.Configuration["Api:Name"] ?? "api";
var environmentName = builder.Environment.EnvironmentName;
var environmentBadgeColor = environmentName switch
{
    "Production" => "brightgreen",
    "Development" => "orange",
    _ => "yellow"
};
var environmentBadgeMarkdown =
    $"![{environmentName}](https://img.shields.io/badge/env-{Uri.EscapeDataString(environmentName)}-{environmentBadgeColor})";

// Serilog og log-database (logging.md)
var logDatabaseSettings = new LogDatabaseSettings(builder.Environment.ContentRootPath);
Directory.CreateDirectory(Path.GetDirectoryName(logDatabaseSettings.DatabasePath)!);
builder.Services.AddSingleton(logDatabaseSettings);
builder.Host.UseSerilog((_, _, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .MinimumLevel.Override("ModelContextProtocol", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.SQLite(
        sqliteDbPath: logDatabaseSettings.DatabasePath,
        tableName: LogDatabaseSettings.TableName,
        storeTimestampInUtc: true,
        maxDatabaseSize: LogDatabaseSettings.SinkMaxSizeMegabytes,
        rollOver: false));

builder.Services.AddControllers();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// OpenAPI (swagger.md)
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<ApiKeySecuritySchemeTransformer>();
    options.AddOperationTransformer<AccessDescriptionTransformer>();
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = apiName;
        document.Info.Description = environmentBadgeMarkdown;
        document.Servers?.Clear();
        return Task.CompletedTask;
    });
});

// MCP-server på /mcp med samme nøgler, adgang og datakilder som API'et. Følger MCP-standarden med JSON-RPC 2.0 (mcp.md)
builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new Implementation
        {
            Name = apiName,
            Version = typeof(McpGuide).Assembly.GetName().Version?.ToString(3) ?? "1.0.0"
        };
        options.ServerInstructions = McpGuide.Instructions;
    })
    .WithHttpTransport(options => options.Stateless = true)
    .AddAuthorizationFilters()
    .WithRequestFilters(filters => filters.AddCallToolFilter(McpToolErrorFilter.Handle))
    .WithToolsFromAssembly()
    .WithPromptsFromAssembly()
    .WithResources(McpGuide.CreateResources());

builder.Services.AddHttpClient();

// app.db (dbcontext.md). Data Source er relativ i appsettings og gøres absolut ud fra ContentRootPath.
var appDb = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Default") ?? "Data Source=app_dbs/app.db");
appDb.DataSource = Path.Combine(builder.Environment.ContentRootPath, appDb.DataSource);
Directory.CreateDirectory(Path.GetDirectoryName(appDb.DataSource)!);
builder.Services.AddDbContext<ApiDbContext>(options => options.UseSqlite(appDb.ToString()));

// Authentication (authentication.md)
builder.Services.AddAuthentication(ApiKeyAuthenticationOptions.Scheme)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationOptions.Scheme, null);

builder.Services.AddAuthorization(options =>
{
    // Alt kræver en nøgle, medmindre det har [AllowAnonymous].
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(AuthorizationPolicies.MasterKeyOnly, policy =>
        policy.RequireClaim(ApiKeyClaimTypes.KeyType, ApiKeyClaimTypes.Master));

    // Projektets egen policy: kun udstedte nøgler, fordi en standard-nøgle er en familie (Family, Follow og deres MCP-tools og prompts).
    options.AddPolicy(AuthorizationPolicies.StandardKeyOnly, policy =>
        policy.RequireClaim(ApiKeyClaimTypes.KeyType, ApiKeyClaimTypes.Standard));
});

// Kryptering af familiemedlemmernes Dexcom-login med nøglen i Family:EncryptionKey (infrastructure/Security)
builder.Services.AddSingleton<ISecretProtector, SecretProtector>();

// Repositories
builder.Services.AddScoped<ILogRepository, LogRepository>();
builder.Services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
builder.Services.AddScoped<IFamilyMemberRepository, FamilyMemberRepository>();
builder.Services.AddScoped<IGlucoseReadingRepository, GlucoseReadingRepository>();

// Managers
builder.Services.AddScoped<IFamilyMemberManager, FamilyMemberManager>();

// Eksterne services
builder.Services.AddScoped<IOllamaConfigurationProvider, OllamaConfigurationProvider>();
builder.Services.AddScoped<OllamaHttpClientFactory>();
builder.Services.AddScoped<IOllamaService, OllamaService>();

builder.Services.AddScoped<IAiGatewayConfigurationProvider, AiGatewayConfigurationProvider>();
builder.Services.AddScoped<AiGatewayHttpClientFactory>();
builder.Services.AddScoped<IAiGatewayService, AiGatewayService>();

builder.Services.AddScoped<IMailService, MailService>();

builder.Services.AddHttpClient<ISmsService, SmsService>((sp, client) =>
{
    var baseUrl = sp.GetRequiredService<IConfiguration>()["Sms:BaseUrl"];
    if (!string.IsNullOrWhiteSpace(baseUrl))
    {
        client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/", UriKind.Absolute);
    }
});

// Dexcom Share: server og application ID fra sektionen Dexcom, login og session følger med hvert kald (se services/Dexcom/Documents/Dexcom.md)
builder.Services.AddScoped<IDexcomConfigurationProvider, DexcomConfigurationProvider>();
builder.Services.AddScoped<DexcomHttpClientFactory>();
builder.Services.AddScoped<IDexcomService, DexcomService>();

// Workers
builder.Services.AddHostedService<LogCleanupWorker>();
builder.Services.AddHostedService<FamilySyncWorker>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
    await dbContext.Database.MigrateAsync();
    await DataSeeder.SeedAsync(dbContext);
}

// Exceptions og tomme 4xx/5xx-svar bliver til ProblemDetails (errorhandling.md)
app.UseExceptionHandler();
app.UseStatusCodePages();

// GET / og GET /api -> Swagger UI. OpenAPI og Swagger UI ligger under /api, og MCP ligger på /mcp (swagger.md).
app.Use(async (context, next) =>
{
    if (context.Request.Path.Value is "/" or "/api" or "/api/" && HttpMethods.IsGet(context.Request.Method))
    {
        context.Response.Redirect("/api/swagger");
        return;
    }

    await next();
});
app.MapOpenApi("/api/openapi/{documentName}.json").AllowAnonymous();
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = "api/swagger";
    options.SwaggerEndpoint("/api/openapi/v1.json", apiName);
    options.DocumentTitle = apiName;
    options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
    options.DefaultModelsExpandDepth(-1);
});

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// MCP-serveren. Kræver en gyldig nøgle (som Bearer, se ApiKeyAuthenticationHandler), og hvert tool har samme [Authorize] som sin API-action (mcp.md).
app.MapMcp(McpPath.Prefix).RequireAuthorization();

app.Run();
