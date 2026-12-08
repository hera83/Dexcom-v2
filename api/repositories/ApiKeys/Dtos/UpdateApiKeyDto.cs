namespace api.Repositories.ApiKeys.Dtos;

public class UpdateApiKeyDto
{
    public string Name { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? ContactNote { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public bool IsActive { get; set; }
}
