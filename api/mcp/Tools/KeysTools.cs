using System.ComponentModel;
using api.Dtos.Keys;
using api.Infrastructure.Authentication;
using api.Infrastructure.Mcp;
using api.Repositories.ApiKeys.Interfaces;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace api.Mcp.Tools;

// Tvillingen til KeysController: samme kald, DTO'er, mapper og adgang (kun master-nøglen).
// En standard-nøgle er en familie, og nøglens navn er familiens navn.
[McpServerToolType]
public class KeysTools(IApiKeyRepository apiKeyRepository)
{
    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_get_all", Title = "Hent alle API-nøgler",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Henter alle udstedte API-nøgler (familierne) sorteret efter navn. Den rå nøgle vises aldrig, kun keyPreview.
        Brug det først for at finde en nøgles id til de andre keys_*-tools.
        Adgang: Kun master-nøglen.
        Fejl: ingen forventede.
        API: GET /api/Keys/GetAll
        """)]
    public async Task<List<GetAllKeysResponseDto>> GetAll(CancellationToken cancellationToken)
    {
        var keys = await apiKeyRepository.GetAllAsync(cancellationToken);
        return keys.Select(x => x.ToGetAllKeysResponseDto()).ToList();
    }

    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_get_by_id", Title = "Hent én API-nøgle",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Henter én API-nøgle med alle felter. Den rå nøgle vises aldrig, kun keyPreview.
        Find id'et med keys_get_all.
        Adgang: Kun master-nøglen.
        Fejl: 404, hvis id'et ikke findes.
        API: GET /api/Keys/GetById/{id}
        """)]
    public async Task<GetByIdKeysResponseDto> GetById(
        [Description("Nøglens id (GUID) fra keys_get_all.")] Guid id,
        CancellationToken cancellationToken)
    {
        var key = await apiKeyRepository.GetByIdAsync(id, cancellationToken) ?? throw KeyNotFound(id);
        return key.ToGetByIdKeysResponseDto();
    }

    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_create", Title = "Opret en API-nøgle",
        ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Opretter en ny standard-nøgle, dvs. en ny familie, og returnerer den rå nøgle i feltet key. Navnet er familiens navn.
        Opretter en ny nøgle hver gang. Tjek med keys_get_all først, om familien allerede har en nøgle.
        Den rå nøgle vises kun denne ene gang og gemmes aldrig. Giv den direkte til brugeren, og gentag den ikke senere. Familien bruger den i headeren x-api-key på /api og som Authorization: Bearer <nøgle> på /mcp.
        Adgang: Kun master-nøglen.
        Fejl: 400 ved ugyldigt input.
        API: POST /api/Keys/Create
        """)]
    public async Task<CreateKeysResponseDto> Create(
        [Description("Den nye nøgle: familiens navn og evt. kontaktperson, note og udløb.")] CreateKeysRequestDto request,
        CancellationToken cancellationToken)
    {
        McpValidation.Validate(request);
        var issued = await apiKeyRepository.CreateAsync(request.ToCreateApiKeyDto(), cancellationToken);
        return issued.ToCreateKeysResponseDto();
    }

    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_update", Title = "Ret en API-nøgle",
        ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Retter en API-nøgles navn, kontaktperson, note, udløb og om den er aktiv. Nøglens værdi ændres ikke.
        Overskriver alle felter, så hent nøglen med keys_get_by_id først, og send de felter, der ikke skal ændres, uændret med. isActive false slår nøglen fra med det samme i både API'et og MCP, så familiens klienter ikke kan bruge den.
        Adgang: Kun master-nøglen.
        Fejl: 400 ved ugyldigt input, 404, hvis id'et ikke findes.
        API: PUT /api/Keys/Update/{id}
        """)]
    public async Task<UpdateKeysResponseDto> Update(
        [Description("Nøglens id (GUID) fra keys_get_all.")] Guid id,
        [Description("Nøglens nye oplysninger. Alle felter overskrives.")] UpdateKeysRequestDto request,
        CancellationToken cancellationToken)
    {
        McpValidation.Validate(request);
        var key = await apiKeyRepository.UpdateAsync(id, request.ToUpdateApiKeyDto(), cancellationToken) ?? throw KeyNotFound(id);
        return key.ToUpdateKeysResponseDto();
    }

    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_delete", Title = "Slet en API-nøgle",
        ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("""
        Sletter en API-nøgle permanent. En standard-nøgle er en familie, så familiens medlemmer og alle deres gemte glukoseværdier slettes også. Medlemmernes Dexcom-konti og følgere ændres ikke.
        Kan ikke fortrydes, og nøglen holder op med at virke med det samme i både API'et og MCP. Vil du kun slå nøglen fra, så brug keys_update med isActive false. Bekræft med brugeren før kaldet.
        Adgang: Kun master-nøglen.
        Fejl: 404, hvis id'et ikke findes.
        API: DELETE /api/Keys/Delete/{id}
        """)]
    public async Task<string> Delete(
        [Description("Nøglens id (GUID) fra keys_get_all.")] Guid id,
        CancellationToken cancellationToken) =>
        await apiKeyRepository.DeleteAsync(id, cancellationToken)
            ? $"API-nøgle {id} er slettet sammen med familiens medlemmer og deres gemte værdier."
            : throw KeyNotFound(id);

    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_rollover", Title = "Rul en API-nøgle over",
        ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Giver en API-nøgle en ny værdi og returnerer den nye rå nøgle i feltet key. Familien og dens medlemmer er uændrede.
        Find id'et med keys_get_all først. Den gamle værdi holder op med at virke med det samme, både i API'et og i MCP, så familiens klienter skal have den nye. Bekræft med brugeren før kaldet.
        Den rå nøgle vises kun denne ene gang. Giv den direkte til brugeren.
        Adgang: Kun master-nøglen.
        Fejl: 404, hvis id'et ikke findes.
        API: POST /api/Keys/Rollover/{id}
        """)]
    public async Task<RolloverKeysResponseDto> Rollover(
        [Description("Nøglens id (GUID) fra keys_get_all.")] Guid id,
        CancellationToken cancellationToken)
    {
        var issued = await apiKeyRepository.RolloverAsync(id, cancellationToken) ?? throw KeyNotFound(id);
        return issued.ToRolloverKeysResponseDto();
    }

    private static Exception KeyNotFound(Guid id) =>
        McpErrors.NotFound($"API-nøgle {id} findes ikke. Find gyldige id'er med keys_get_all.");
}
