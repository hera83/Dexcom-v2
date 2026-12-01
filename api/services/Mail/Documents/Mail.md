# Mail (service)

**Formål:** Sender mails via SMTP og læser, henter og sletter mails via IMAP (MailKit).
**Brug det når:** opgaven skal sende en mail eller læse en postkasse.
**Brug det ikke til:** at gemme mails eller vedhæftninger i appen. Det gør kalderen via et repository (se `files.md`).
**Eksternt system og konfiguration:** en SMTP- og en IMAP-server. Sektionerne `Mail:Smtp` (`Host`, `Port`, `SecureSocketOptions`, `Username`, `Password`, `FromAddress`, `FromName`) og `Mail:Imap` (`Host`, `Port`, `SecureSocketOptions`, `Username`, `Password`) i `appsettings.json`. `Password` er en secret. Light pattern uden `HttpClient`. Konfigurationen læses ved hvert kald.

## Metoder
| Gruppe (`Dtos/<Gruppe>/`) | Metode | Beskrivelse |
|---|---|---|
| Smtp | `SendMailAsync(SendMailRequestDto)` | Sender en mail med to/cc/bcc, reply-to, tekst/HTML og vedhæftninger. Returnerer message-id. |
| Imap | `ReadMailAsync(ReadMailRequestDto?)` | Lister mails i en mappe med filtre (fx kun ulæste). |
| Imap | `GetMailAsync(uint uid, string folder, bool markAsSeen)` | Henter én mail, eller `null` hvis den ikke findes. |
| Imap | `GetFolderStatusAsync(string folder)` | Antal mails og ulæste i en mappe (`FolderStatusDto`). |
| Imap | `DeleteMailAsync(uint uid, string folder)` | Sletter en mail. `false` hvis den ikke findes. |

Vedhæftninger (`AttachmentDto`) ligger i `Dtos/Common/`, fordi både afsendelse og læsning bruger dem.

## Faldgruber
- Alle fejl kastes som `MailException` med den status, appen svarer med. Fang den aldrig lokalt: `GlobalExceptionHandler` laver den om til ProblemDetails. Alle public metoder går gennem `RunAsync`, og forbindelsen oprettes i `ConnectAsync`. Oversættelsen:
  - `Mail:Smtp:Host`, `Mail:Smtp:FromAddress` eller `Mail:Imap:Host` er tom → **500** med nøglens navn (ved kaldet, ikke ved opstart).
  - Ingen modtagere, en ugyldig adresse eller indholdstype, eller en modtager, som serveren afviser → **400**.
  - En IMAP-mappe findes ikke → **404**.
  - Serveren kan ikke nås, eller TLS fejler → **502** med host, port og de nøgler, der skal tjekkes (`Port`, `SecureSocketOptions`).
  - Login afvises → **502** med navnene `…:Username` og `…:Password` (aldrig værdierne). Serveren afviser afsenderen → **502** med `Mail:Smtp:FromAddress`.
  - Andre kommando- og protokolfejl, eller forbindelsen afbrydes → **502** med serverens svar.
  - Timeout (MailKits standard på 2 minutter, ingen konfigurationsnøgle) → **504**.
  - Ukendte exceptions oversættes ikke og bliver til 500.
- `MailService` hedder det samme som MailKits basisklasse `MailKit.MailService`. Brug det fulde navn, når der menes MailKits klasse, og aliasset `IMailService` for appens interface.
- `uid` er kun entydig inden for én IMAP-mappe. Send altid den samme `folder` med, som mailen blev læst fra.
- `SecureSocketOptions` er MailKits enum-navne (`StartTls`, `SslOnConnect`, `None`, `Auto`).
