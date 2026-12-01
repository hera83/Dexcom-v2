namespace api.Services.Mail.Dtos.Imap;

public sealed class FolderStatusDto
{
    public int TotalCount { get; set; }
    public int UnseenCount { get; set; }
}
