namespace api.Managers.FamilyMembers.Dtos;

/// <summary>Det, der kan rettes på et medlem uden login. Et nyt Dexcom-login er UpdateMemberLoginDto.</summary>
public class UpdateMemberDto
{
    public string Name { get; set; } = string.Empty;
}
