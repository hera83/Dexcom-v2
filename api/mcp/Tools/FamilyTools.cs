using System.ComponentModel;
using api.Dtos.Family;
using api.Infrastructure.Authentication;
using api.Infrastructure.Mcp;
using api.Managers.FamilyMembers.Dtos;
using api.Managers.FamilyMembers.Interfaces;
using api.Repositories.FamilyMembers.Interfaces;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace api.Mcp.Tools;

// Tvillingen til FamilyController: samme kald, DTO'er, mapper og adgang (StandardKeyOnly). Family/Create og Family/UpdateLogin har bevidst intet tool,
// fordi de tager Dexcom-adgangskoden (se api/.claude/CLAUDE.md, Bevidste afvigelser).
[McpServerToolType]
public class FamilyTools(
    IFamilyMemberRepository familyMemberRepository,
    IFamilyMemberManager familyMemberManager)
{
    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerTool(Name = "family_get_all", Title = "Hent familiens medlemmer",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Henter familiens medlemmer (de personer, der bærer en Dexcom-sensor) sorteret efter navn, med status og tidspunktet for den nyeste værdi.
        Brug det først for at finde et medlems id, som de andre family_*- og follow_*-tools skal have.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        Fejl: ingen forventede.
        API: GET /api/Family/GetAll
        """)]
    public async Task<List<GetAllFamilyResponseDto>> GetAll(
        RequestContext<CallToolRequestParams> context,
        CancellationToken cancellationToken)
    {
        var members = await familyMemberRepository.GetAllInFamilyAsync(FamilyId(context), cancellationToken);
        return members.Select(x => x.ToGetAllFamilyResponseDto()).ToList();
    }

    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerTool(Name = "family_get_by_id", Title = "Hent ét medlem",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Henter ét medlem med status (Active eller Passive), årsagen til en passiv status og tidspunkterne for den nyeste værdi og den sidste hentning fra Dexcom.
        Find id'et med family_get_all.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        Fejl: 404, hvis medlemmet ikke findes i familien.
        API: GET /api/Family/GetById/{id}
        """)]
    public async Task<GetByIdFamilyResponseDto> GetById(
        [Description("Medlemmets id (GUID) fra family_get_all.")] Guid id,
        RequestContext<CallToolRequestParams> context,
        CancellationToken cancellationToken)
    {
        var member = await familyMemberRepository.GetInFamilyAsync(FamilyId(context), id, cancellationToken)
            ?? throw MemberNotFound(id);
        return member.ToGetByIdFamilyResponseDto();
    }

    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerTool(Name = "family_update", Title = "Ret et medlems navn",
        ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Retter et medlems navn, dvs. de felter, der ikke har med Dexcom-login at gøre. Kalder ikke Dexcom.
        Find id'et med family_get_all. Navnet overskrives. Et nyt Dexcom-login kan ikke gives via MCP: det gør en person via API'et (Family/UpdateLogin).
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        Fejl: 400 ved et ugyldigt navn, 404, hvis medlemmet ikke findes i familien, 409, hvis familien har et andet medlem med navnet.
        API: PUT /api/Family/Update/{id}
        """)]
    public async Task<UpdateFamilyResponseDto> Update(
        [Description("Medlemmets id (GUID) fra family_get_all.")] Guid id,
        [Description("Medlemmets nye navn.")] UpdateFamilyRequestDto request,
        RequestContext<CallToolRequestParams> context,
        CancellationToken cancellationToken)
    {
        McpValidation.Validate(request);
        var result = await familyMemberManager.UpdateAsync(FamilyId(context), id, request.ToUpdateMemberDto(), cancellationToken);
        return result.Result switch
        {
            UpdateMemberResult.Success when result.Member is not null => result.Member.ToUpdateFamilyResponseDto(),
            UpdateMemberResult.NameAlreadyExists => throw McpErrors.Conflict(
                "Familien har allerede et medlem med det navn. Se navnene med family_get_all, og vælg et andet."),
            _ => throw MemberNotFound(id)
        };
    }

    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerTool(Name = "family_delete", Title = "Fjern et medlem",
        ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("""
        Fjerner et medlem fra familien permanent sammen med alle medlemmets gemte glukoseværdier. Medlemmets Dexcom-konto og følgere ændres ikke.
        Kan ikke fortrydes, og medlemmet kan kun tilføjes igen af en person via API'et med Dexcom-login. Bekræft med brugeren før kaldet.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        Fejl: 404, hvis medlemmet ikke findes i familien.
        API: DELETE /api/Family/Delete/{id}
        """)]
    public async Task<string> Delete(
        [Description("Medlemmets id (GUID) fra family_get_all.")] Guid id,
        RequestContext<CallToolRequestParams> context,
        CancellationToken cancellationToken) =>
        await familyMemberRepository.DeleteInFamilyAsync(FamilyId(context), id, cancellationToken)
            ? $"Medlemmet {id} er fjernet fra familien sammen med alle gemte værdier."
            : throw MemberNotFound(id);

    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerTool(Name = "family_get_values", Title = "Hent et medlems glukoseværdier",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Henter et medlems gemte glukoseværdier i mmol/L med tidspunkt og trendpil, ældste først. Standard er det seneste døgn, og perioden må højst være 31 dage.
        Find id'et med family_get_all. Værdierne kommer fra API'ets egen database, som opdateres fra Dexcom kort efter hver måling (sensoren måler hvert 5. minut). Brug family_get_statistics til nøgletal for en længere periode.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        Fejl: 400 ved en ugyldig periode, 404, hvis medlemmet ikke findes i familien.
        API: GET /api/Family/GetValues/{id}
        """)]
    public async Task<GetValuesFamilyResponseDto> GetValues(
        [Description("Medlemmets id (GUID) fra family_get_all.")] Guid id,
        RequestContext<CallToolRequestParams> context,
        [Description("Perioden. Udelad for det seneste døgn.")] GetValuesFamilyRequestDto? request = null,
        CancellationToken cancellationToken = default)
    {
        request ??= new GetValuesFamilyRequestDto();
        McpValidation.Validate(request);
        var values = await familyMemberManager.GetValuesAsync(FamilyId(context), id, request.ToGetValuesDto(DateTime.UtcNow), cancellationToken)
            ?? throw MemberNotFound(id);
        return values.ToGetValuesFamilyResponseDto(id);
    }

    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerTool(Name = "family_get_statistics", Title = "Hent statistik for et medlem",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Beregner statistik for et medlems gemte glukoseværdier i en periode: Time in Range (andelen af tiden fra Low til High), tid under og over, gennemsnit, standardafvigelse, laveste og højeste værdi, variationskoefficient og estimeret HbA1c (GMI). Standard er de seneste 14 dage og 3.9-10.0 mmol/L, og perioden må højst være 90 dage.
        Find id'et med family_get_all. Se på coveragePercent: er dækningen lav, bygger tallene på få målinger. Statistikken erstatter ikke en vurdering fra behandleren.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        Fejl: 400 ved en ugyldig periode eller ugyldige grænser, 404, hvis medlemmet ikke findes i familien.
        API: GET /api/Family/GetStatistics/{id}
        """)]
    public async Task<GetStatisticsFamilyResponseDto> GetStatistics(
        [Description("Medlemmets id (GUID) fra family_get_all.")] Guid id,
        RequestContext<CallToolRequestParams> context,
        [Description("Periode og interval. Udelad for de seneste 14 dage og 3.9-10.0 mmol/L.")] GetStatisticsFamilyRequestDto? request = null,
        CancellationToken cancellationToken = default)
    {
        request ??= new GetStatisticsFamilyRequestDto();
        McpValidation.Validate(request);
        var statistics = await familyMemberManager.GetStatisticsAsync(FamilyId(context), id, request.ToGetStatisticsDto(DateTime.UtcNow), cancellationToken)
            ?? throw MemberNotFound(id);
        return statistics.ToGetStatisticsFamilyResponseDto(id);
    }

    private static Exception MemberNotFound(Guid id) =>
        McpErrors.NotFound($"Medlemmet {id} findes ikke i familien. Find gyldige id'er med family_get_all.");

    // StandardKeyOnly på hvert tool sikrer, at kalderen er en standard-nøgle og dermed har et nøgle-id (familien).
    private static Guid FamilyId(RequestContext<CallToolRequestParams> context) =>
        (context.User is null ? null : ApiKeyPrincipal.GetKeyId(context.User))
        ?? throw new InvalidOperationException("Kalderen har intet nøgle-id, selv om StandardKeyOnly kræver det.");
}
