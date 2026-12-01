using api.Services.Mail.Dtos.Imap;
using api.Services.Mail.Dtos.Smtp;

namespace api.Services.Mail.Interfaces;

public interface IMailService
{
    Task<SendMailResponseDto> SendMailAsync(SendMailRequestDto request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReadMailResponseDto>> ReadMailAsync(ReadMailRequestDto? request = null, CancellationToken cancellationToken = default);

    Task<ReadMailResponseDto?> GetMailAsync(uint uid, string folder = "INBOX", bool markAsSeen = false, CancellationToken cancellationToken = default);

    Task<FolderStatusDto> GetFolderStatusAsync(string folder = "INBOX", CancellationToken cancellationToken = default);

    Task<bool> DeleteMailAsync(uint uid, string folder = "INBOX", CancellationToken cancellationToken = default);
}
