namespace api.Infrastructure.Authentication;

public static class AuthorizationPolicies
{
    public const string MasterKeyOnly = "MasterKeyOnly";

    /// <summary>Kun standard-nøgler. En standard-nøgle er en familie (FamilyController).</summary>
    public const string StandardKeyOnly = "StandardKeyOnly";
}
