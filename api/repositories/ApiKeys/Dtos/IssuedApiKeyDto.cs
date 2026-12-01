namespace api.Repositories.ApiKeys.Dtos;

/// <summary>En nøgle med dens rå værdi. Returneres kun af CreateAsync og RolloverAsync, og den rå værdi gemmes aldrig.</summary>
public class IssuedApiKeyDto
{
    public ApiKeyDto ApiKey { get; set; } = new();
    public string RawKey { get; set; } = string.Empty;
}
