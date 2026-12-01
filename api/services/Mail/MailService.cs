using System.Net;
using System.Net.Sockets;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MailKit.Security;
using MimeKit;
using MimeKit.Utils;
using api.Services.Mail.Dtos.Common;
using api.Services.Mail.Dtos.Imap;
using api.Services.Mail.Dtos.Smtp;
using IMailService = api.Services.Mail.Interfaces.IMailService;

namespace api.Services.Mail;

public class MailService(IConfiguration configuration) : IMailService
{
    private const string SmtpSection = "Mail:Smtp";
    private const string ImapSection = "Mail:Imap";

    public Task<SendMailResponseDto> SendMailAsync(SendMailRequestDto request, CancellationToken cancellationToken = default) =>
        RunAsync(SmtpSection, async () =>
        {
            if (request.To.Count + request.Cc.Count + request.Bcc.Count == 0)
            {
                throw new MailException(HttpStatusCode.BadRequest, "Mailen har ingen modtagere. Angiv mindst én i To, Cc eller Bcc.");
            }

            var fromAddress = RequireSetting($"{SmtpSection}:FromAddress");
            var fromName = configuration[$"{SmtpSection}:FromName"];

            var message = new MimeMessage
            {
                MessageId = MimeUtils.GenerateMessageId(),
                Date = DateTimeOffset.UtcNow,
                Subject = request.Subject,
            };
            message.From.Add(new MailboxAddress(fromName, fromAddress));
            message.To.AddRange(request.To.Select(MailboxAddress.Parse));
            message.Cc.AddRange(request.Cc.Select(MailboxAddress.Parse));
            message.Bcc.AddRange(request.Bcc.Select(MailboxAddress.Parse));
            if (!string.IsNullOrWhiteSpace(request.ReplyTo))
            {
                message.ReplyTo.Add(MailboxAddress.Parse(request.ReplyTo));
            }

            var bodyBuilder = new BodyBuilder
            {
                TextBody = request.TextBody,
                HtmlBody = request.HtmlBody,
            };
            foreach (var attachment in request.Attachments)
            {
                bodyBuilder.Attachments.Add(attachment.FileName, attachment.Content, ContentType.Parse(attachment.ContentType));
            }
            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await ConnectAsync(client, SmtpSection, 587, cancellationToken);
            try
            {
                await client.SendAsync(message, cancellationToken);
            }
            finally
            {
                await DisconnectAsync(client, cancellationToken);
            }

            return new SendMailResponseDto
            {
                MessageId = message.MessageId,
                SentAtUtc = DateTime.UtcNow,
            };
        }, cancellationToken);

    public Task<IReadOnlyList<ReadMailResponseDto>> ReadMailAsync(ReadMailRequestDto? request = null, CancellationToken cancellationToken = default) =>
        RunAsync<IReadOnlyList<ReadMailResponseDto>>(ImapSection, async () =>
        {
            request ??= new ReadMailRequestDto();

            using var client = new ImapClient();
            await ConnectAsync(client, ImapSection, 993, cancellationToken);
            try
            {
                var folder = await OpenFolderAsync(client, request.Folder, request.MarkAsSeen ? FolderAccess.ReadWrite : FolderAccess.ReadOnly, cancellationToken);

                var query = request.UnseenOnly ? SearchQuery.NotSeen : SearchQuery.All;
                var uids = await folder.SearchAsync(query, cancellationToken);
                if (request.MaxCount > 0 && uids.Count > request.MaxCount)
                {
                    uids = uids.Skip(uids.Count - request.MaxCount).ToList();
                }

                if (uids.Count == 0)
                {
                    return [];
                }

                var summaries = await folder.FetchAsync(uids, MessageSummaryItems.UniqueId | MessageSummaryItems.Flags, cancellationToken);
                var flagsByUid = summaries.ToDictionary(s => s.UniqueId, s => s.Flags ?? MessageFlags.None);

                var results = new List<ReadMailResponseDto>();
                foreach (var uid in uids)
                {
                    var message = await folder.GetMessageAsync(uid, cancellationToken);
                    var isSeen = flagsByUid.TryGetValue(uid, out var flags) && flags.HasFlag(MessageFlags.Seen);

                    results.Add(MapMessage(uid, message, isSeen));

                    if (request.MarkAsSeen && !isSeen)
                    {
                        await folder.AddFlagsAsync(uid, MessageFlags.Seen, true, cancellationToken);
                    }
                }

                return results;
            }
            finally
            {
                await DisconnectAsync(client, cancellationToken);
            }
        }, cancellationToken);

    public Task<ReadMailResponseDto?> GetMailAsync(uint uid, string folder = "INBOX", bool markAsSeen = false, CancellationToken cancellationToken = default) =>
        RunAsync<ReadMailResponseDto?>(ImapSection, async () =>
        {
            using var client = new ImapClient();
            await ConnectAsync(client, ImapSection, 993, cancellationToken);
            try
            {
                var mailFolder = await OpenFolderAsync(client, folder, markAsSeen ? FolderAccess.ReadWrite : FolderAccess.ReadOnly, cancellationToken);

                var uniqueId = new UniqueId(uid);
                try
                {
                    var message = await mailFolder.GetMessageAsync(uniqueId, cancellationToken);
                    var summary = await mailFolder.FetchAsync([uniqueId], MessageSummaryItems.Flags, cancellationToken);
                    var isSeen = summary.Count > 0 && (summary[0].Flags ?? MessageFlags.None).HasFlag(MessageFlags.Seen);

                    if (markAsSeen && !isSeen)
                    {
                        await mailFolder.AddFlagsAsync(uniqueId, MessageFlags.Seen, true, cancellationToken);
                        isSeen = true;
                    }

                    return MapMessage(uniqueId, message, isSeen);
                }
                catch (MessageNotFoundException)
                {
                    return null;
                }
            }
            finally
            {
                await DisconnectAsync(client, cancellationToken);
            }
        }, cancellationToken);

    public Task<FolderStatusDto> GetFolderStatusAsync(string folder = "INBOX", CancellationToken cancellationToken = default) =>
        RunAsync(ImapSection, async () =>
        {
            using var client = new ImapClient();
            await ConnectAsync(client, ImapSection, 993, cancellationToken);
            try
            {
                var mailFolder = await OpenFolderAsync(client, folder, FolderAccess.ReadOnly, cancellationToken);
                await mailFolder.StatusAsync(StatusItems.Count | StatusItems.Unread, cancellationToken);

                return new FolderStatusDto
                {
                    TotalCount = mailFolder.Count,
                    UnseenCount = mailFolder.Unread,
                };
            }
            finally
            {
                await DisconnectAsync(client, cancellationToken);
            }
        }, cancellationToken);

    public Task<bool> DeleteMailAsync(uint uid, string folder = "INBOX", CancellationToken cancellationToken = default) =>
        RunAsync(ImapSection, async () =>
        {
            using var client = new ImapClient();
            await ConnectAsync(client, ImapSection, 993, cancellationToken);
            try
            {
                var mailFolder = await OpenFolderAsync(client, folder, FolderAccess.ReadWrite, cancellationToken);

                var uniqueId = new UniqueId(uid);
                try
                {
                    await mailFolder.AddFlagsAsync(uniqueId, MessageFlags.Deleted, true, cancellationToken);
                }
                catch (MessageNotFoundException)
                {
                    return false;
                }

                await mailFolder.ExpungeAsync([uniqueId], cancellationToken);
                return true;
            }
            finally
            {
                await DisconnectAsync(client, cancellationToken);
            }
        }, cancellationToken);

    private static ReadMailResponseDto MapMessage(UniqueId uid, MimeMessage message, bool isSeen)
    {
        var attachments = new List<AttachmentDto>();
        foreach (var part in message.Attachments.OfType<MimePart>())
        {
            if (part.Content is null)
            {
                continue;
            }

            using var memoryStream = new MemoryStream();
            part.Content.DecodeTo(memoryStream);
            attachments.Add(new AttachmentDto
            {
                FileName = part.FileName ?? "attachment",
                ContentType = part.ContentType.MimeType,
                Content = memoryStream.ToArray(),
            });
        }

        return new ReadMailResponseDto
        {
            Uid = uid.Id,
            MessageId = message.MessageId,
            From = message.From.Mailboxes.FirstOrDefault()?.Address ?? string.Empty,
            To = message.To.Mailboxes.Select(m => m.Address).ToList(),
            Subject = message.Subject ?? string.Empty,
            TextBody = message.TextBody,
            HtmlBody = message.HtmlBody,
            ReceivedAtUtc = message.Date.UtcDateTime,
            IsSeen = isSeen,
            Attachments = attachments,
        };
    }

    private static async Task<IMailFolder> OpenFolderAsync(ImapClient client, string folder, FolderAccess access, CancellationToken cancellationToken)
    {
        var mailFolder = string.Equals(folder, "INBOX", StringComparison.OrdinalIgnoreCase)
            ? client.Inbox
            : await client.GetFolderAsync(folder, cancellationToken);

        await mailFolder.OpenAsync(access, cancellationToken);
        return mailFolder;
    }

    // Forbinder og logger ind. Fejl her oversættes med host, port og konfigurationsnøgler (services.md regel 15).
    private async Task ConnectAsync(MailKit.MailService client, string section, int defaultPort, CancellationToken cancellationToken)
    {
        var host = RequireSetting($"{section}:Host");
        var port = configuration.GetValue<int?>($"{section}:Port") ?? defaultPort;
        var username = configuration[$"{section}:Username"];
        var password = configuration[$"{section}:Password"];
        var secureSocketOptions = ParseSecureSocketOptions(configuration[$"{section}:SecureSocketOptions"]);

        try
        {
            await client.ConnectAsync(host, port, secureSocketOptions, cancellationToken);
        }
        catch (SslHandshakeException ex)
        {
            throw new MailException(HttpStatusCode.BadGateway,
                $"TLS-forhandlingen med mailserveren {host}:{port} fejlede. Tjek {section}:Port og {section}:SecureSocketOptions. {ex.Message}");
        }
        catch (SocketException ex)
        {
            throw new MailException(HttpStatusCode.BadGateway,
                $"Kunne ikke forbinde til mailserveren {host}:{port} ({section}:Host og {section}:Port): {ex.Message}");
        }
        catch (IOException ex)
        {
            throw new MailException(HttpStatusCode.BadGateway,
                $"Forbindelsen til mailserveren {host}:{port} blev afbrudt under opkoblingen ({section}:SecureSocketOptions): {ex.Message}");
        }

        if (!string.IsNullOrWhiteSpace(username))
        {
            try
            {
                await client.AuthenticateAsync(username, password ?? string.Empty, cancellationToken);
            }
            catch (AuthenticationException ex)
            {
                throw new MailException(HttpStatusCode.BadGateway,
                    $"Mailserveren {host} afviste login. Tjek {section}:Username og {section}:Password. {ex.Message}");
            }
        }
    }

    private static async Task DisconnectAsync(MailKit.MailService client, CancellationToken cancellationToken)
    {
        if (client.IsConnected)
        {
            await client.DisconnectAsync(true, cancellationToken);
        }
    }

    private string RequireSetting(string key)
    {
        var value = configuration[key];
        return string.IsNullOrWhiteSpace(value)
            ? throw new MailException(HttpStatusCode.InternalServerError, $"{key} er ikke sat.")
            : value;
    }

    // Alle public metoder går herigennem, så MailKits og MimeKits exceptions oversættes ét sted (services.md regel 15).
    // Ukendte exceptions fanges ikke og bliver til en 500 i GlobalExceptionHandler.
    private static async Task<T> RunAsync<T>(string section, Func<Task<T>> action, CancellationToken cancellationToken)
    {
        try
        {
            return await action();
        }
        catch (MailException)
        {
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
        {
            throw new MailException(HttpStatusCode.GatewayTimeout, $"Mailserveren ({section}) svarede ikke i tide. {ex.Message}");
        }
        catch (ParseException ex)
        {
            throw new MailException(HttpStatusCode.BadRequest, $"Ugyldig mailadresse eller indholdstype: {ex.Message}");
        }
        catch (FolderNotFoundException ex)
        {
            throw new MailException(HttpStatusCode.NotFound, $"Mappen '{ex.FolderName}' findes ikke på mailserveren.");
        }
        catch (SmtpCommandException ex) when (ex.ErrorCode == SmtpErrorCode.RecipientNotAccepted)
        {
            throw new MailException(HttpStatusCode.BadRequest, $"Mailserveren afviste modtageren {ex.Mailbox}: {ex.Message}");
        }
        catch (SmtpCommandException ex) when (ex.ErrorCode == SmtpErrorCode.SenderNotAccepted)
        {
            throw new MailException(HttpStatusCode.BadGateway, $"Mailserveren afviste afsenderen. Tjek {SmtpSection}:FromAddress. {ex.Message}");
        }
        catch (CommandException ex)
        {
            throw new MailException(HttpStatusCode.BadGateway, $"Mailserveren ({section}) afviste kommandoen: {ex.Message}");
        }
        catch (ProtocolException ex)
        {
            throw new MailException(HttpStatusCode.BadGateway, $"Protokolfejl i forbindelsen til mailserveren ({section}): {ex.Message}");
        }
        catch (Exception ex) when (ex is ServiceNotConnectedException or ServiceNotAuthenticatedException or IOException or SocketException)
        {
            throw new MailException(HttpStatusCode.BadGateway, $"Forbindelsen til mailserveren ({section}) blev afbrudt: {ex.Message}");
        }
    }

    private static SecureSocketOptions ParseSecureSocketOptions(string? value) =>
        Enum.TryParse<SecureSocketOptions>(value, ignoreCase: true, out var result)
            ? result
            : SecureSocketOptions.Auto;
}
