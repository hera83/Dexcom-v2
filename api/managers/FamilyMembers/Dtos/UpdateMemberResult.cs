namespace api.Managers.FamilyMembers.Dtos;

public enum UpdateMemberResult
{
    Success,

    /// <summary>Medlemmet findes ikke i familien.</summary>
    NotFound,

    /// <summary>Familien har allerede et andet medlem med navnet.</summary>
    NameAlreadyExists
}
