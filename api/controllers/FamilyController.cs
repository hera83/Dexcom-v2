using api.Dtos.Family;
using api.Infrastructure.Authentication;
using api.Managers.FamilyMembers.Dtos;
using api.Managers.FamilyMembers.Interfaces;
using api.Repositories.FamilyMembers.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

// Familien er standard-nøglen, der kalder, og familiens navn er nøglens navn. Familier administreres i KeysController.
// Her administreres kun familiens medlemmer. Et medlem i en anden familie giver 404, ligesom et medlem, der ikke findes.
[ApiController]
[Route("api/[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
public class FamilyController(
    IFamilyMemberRepository familyMemberRepository,
    IFamilyMemberManager familyMemberManager) : ControllerBase
{
    private const string DexcomAccountNotFoundDetail = "Der er ikke fundet en Dexcom-konto med disse oplysninger.";
    private const string DexcomAccountLockedDetail =
        "Dexcom har låst kontoen efter for mange forkerte login-forsøg. Vent ca. 15 minutter, og tjek adgangskoden, før du prøver igen.";
    private const string NameAlreadyExistsDetail = "Familien har allerede et medlem med det navn.";

    [HttpGet]
    public async Task<ActionResult<List<GetAllFamilyResponseDto>>> GetAll(CancellationToken cancellationToken)
    {
        var members = await familyMemberRepository.GetAllInFamilyAsync(FamilyId, cancellationToken);
        return Ok(members.Select(x => x.ToGetAllFamilyResponseDto()).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdFamilyResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var member = await familyMemberRepository.GetInFamilyAsync(FamilyId, id, cancellationToken);
        if (member is null)
        {
            return NotFound();
        }

        return Ok(member.ToGetByIdFamilyResponseDto());
    }

    [HttpPost]
    public async Task<ActionResult<CreateFamilyResponseDto>> Create(CreateFamilyRequestDto request, CancellationToken cancellationToken)
    {
        var result = await familyMemberManager.CreateAsync(FamilyId, request.ToCreateMemberDto(), cancellationToken);
        return result.Result switch
        {
            CreateMemberResult.Success when result.Member is not null => CreatedAtAction(nameof(GetById), new { id = result.Member.Id },
                result.Member.ToCreateFamilyResponseDto(result.ImportedReadings)),
            CreateMemberResult.NameAlreadyExists => Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Navnet findes allerede", detail: NameAlreadyExistsDetail),
            CreateMemberResult.DexcomAccountAlreadyMember => Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Dexcom-kontoen er allerede medlem", detail: "Dexcom-kontoen er allerede medlem af en familie."),
            CreateMemberResult.DexcomAccountLocked => Problem(statusCode: StatusCodes.Status429TooManyRequests,
                title: "Dexcom-kontoen er låst", detail: DexcomAccountLockedDetail),
            _ => Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "Dexcom-kontoen blev ikke fundet", detail: DexcomAccountNotFoundDetail)
        };
    }

    // Kun det, der ikke har med login at gøre, så det kan bruges uden credentials (også fra MCP). Nyt login: UpdateLogin.
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateFamilyResponseDto>> Update(Guid id, UpdateFamilyRequestDto request, CancellationToken cancellationToken)
    {
        var result = await familyMemberManager.UpdateAsync(FamilyId, id, request.ToUpdateMemberDto(), cancellationToken);
        return result.Result switch
        {
            UpdateMemberResult.Success when result.Member is not null => Ok(result.Member.ToUpdateFamilyResponseDto()),
            UpdateMemberResult.NameAlreadyExists => Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Navnet findes allerede", detail: NameAlreadyExistsDetail),
            _ => NotFound()
        };
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateLoginFamilyResponseDto>> UpdateLogin(Guid id, UpdateLoginFamilyRequestDto request, CancellationToken cancellationToken)
    {
        var result = await familyMemberManager.UpdateLoginAsync(FamilyId, id, request.ToUpdateMemberLoginDto(), cancellationToken);
        return result.Result switch
        {
            UpdateMemberLoginResult.Success when result.Member is not null =>
                Ok(result.Member.ToUpdateLoginFamilyResponseDto(result.ImportedReadings)),
            UpdateMemberLoginResult.DifferentDexcomAccount => Problem(statusCode: StatusCodes.Status409Conflict,
                title: "En anden Dexcom-konto",
                detail: "Brugernavnet hører til en anden Dexcom-konto end medlemmets. Opret et nyt medlem i stedet."),
            UpdateMemberLoginResult.DexcomAccountLocked => Problem(statusCode: StatusCodes.Status429TooManyRequests,
                title: "Dexcom-kontoen er låst", detail: DexcomAccountLockedDetail),
            UpdateMemberLoginResult.DexcomAccountNotFound => Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "Dexcom-kontoen blev ikke fundet", detail: DexcomAccountNotFoundDetail),
            _ => NotFound()
        };
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await familyMemberRepository.DeleteInFamilyAsync(FamilyId, id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetValuesFamilyResponseDto>> GetValues(
        Guid id,
        [FromQuery] GetValuesFamilyRequestDto request,
        CancellationToken cancellationToken)
    {
        var values = await familyMemberManager.GetValuesAsync(FamilyId, id, request.ToGetValuesDto(DateTime.UtcNow), cancellationToken);
        if (values is null)
        {
            return NotFound();
        }

        return Ok(values.ToGetValuesFamilyResponseDto(id));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetStatisticsFamilyResponseDto>> GetStatistics(
        Guid id,
        [FromQuery] GetStatisticsFamilyRequestDto request,
        CancellationToken cancellationToken)
    {
        var statistics = await familyMemberManager.GetStatisticsAsync(FamilyId, id, request.ToGetStatisticsDto(DateTime.UtcNow), cancellationToken);
        if (statistics is null)
        {
            return NotFound();
        }

        return Ok(statistics.ToGetStatisticsFamilyResponseDto(id));
    }

    // StandardKeyOnly sikrer, at kalderen er en standard-nøgle og dermed har et nøgle-id.
    private Guid FamilyId => ApiKeyPrincipal.GetKeyId(User)
        ?? throw new InvalidOperationException("Kalderen har intet nøgle-id, selv om StandardKeyOnly kræver det.");
}
