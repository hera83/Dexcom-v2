# Sms (service)

**Formål:** Klient til det interne SMS-API: send og læs SMS'er, følg status, administrér abonnementer (webhooks) og se forbrug og saldo.
**Brug det når:** opgaven skal sende eller modtage SMS'er eller vise SMS-forbrug.
**Brug det ikke til:** at gemme SMS'er i appens egen database. Det gør kalderen via et repository (se `managers.md`).
**Eksternt system og konfiguration:** SMS-API'et (`api/...`, camelCase JSON). Sektionen `Sms` i `appsettings.json`: `BaseUrl` (sættes som `BaseAddress` på den typed `HttpClient` i `Program.cs`) og `ApiKey` (secret, sendes som `x-api-key`). Light pattern.

## Metoder
| Gruppe (`Dtos/<Gruppe>/`) | Metode | Beskrivelse |
|---|---|---|
| Health | `GetHealthAsync()` | SMS-API'ets helbred. |
| Cost | `GetCurrentCostAsync()` | Forbrug i indeværende periode. |
| Cost | `GetCostHistoryAsync()` | Forbrug pr. periode. |
| Cost | `GetUsageReportCostAsync(GetUsageReportCostRequestDto)` | Detaljeret forbrugsrapport med paging. |
| Cost | `GetBalanceCostAsync()` | Nuværende saldo. |
| Sms | `SendSmsAsync(SendSmsRequestDto)` | Sender en SMS. |
| Sms | `GetSmsStatusAsync(GetStatusSmsRequestDto)` | Leveringsstatus for sendte SMS'er. |
| Sms | `ReadSmsAsync(string? phoneNumber)` | Modtagne SMS'er, evt. filtreret på nummer. |
| Sms | `DeleteSmsAsync(Guid id)` | Sletter en SMS. `false` hvis den ikke findes. |
| Subscriptions | `GetAllSubscriptionsAsync(...)` | Abonnementer, filtreret på nummer, aktiv-status og nøgle. |
| Subscriptions | `GetSubscriptionByIdAsync(Guid id)` | Ét abonnement. |
| Subscriptions | `CreateSubscriptionAsync(CreateSubscriptionsRequestDto)` | Opretter et abonnement (numre, periode, webhook). |
| Subscriptions | `UpdateSubscriptionAsync(Guid id, UpdateSubscriptionsRequestDto)` | Opdaterer et abonnement. |
| Subscriptions | `DeleteSubscriptionAsync(Guid id)` | Sletter et abonnement. `false` hvis det ikke findes. |

## Faldgruber
- Alle metoder (undtagen health) tager en valgfri `apiKey`. Udelades den, bruges `Sms:ApiKey` fra konfigurationen.
- Alle fejl kastes som `SmsException` (`StatusCode` til appens svar, `UpstreamStatusCode` fra SMS-API'et). Fang den aldrig lokalt: `GlobalExceptionHandler` laver den om til ProblemDetails. Oversættelsen sker i `SendAsync`, `EnsureSuccessAsync` og `ReadJsonAsync`:
  - `Sms:BaseUrl` er tom (ingen `BaseAddress`) → **500** med nøglens navn.
  - SMS-API'et kan ikke nås → **502**. Timeout (`HttpClient`'ens standard på 100 sekunder, ingen konfigurationsnøgle) → **504**.
  - 401 (nøglen i `Sms:ApiKey` eller den medsendte `apiKey` er forkert) → **502**. 403 → **403**.
  - Svaret kan ikke læses som DTO'en → **502**. En tom body giver `null`/en tom liste.
  - Alle andre statuskoder sendes videre med `detail` (ellers `title`) fra SMS-API'ets ProblemDetails (`Dtos/Errors/ErrorResponseDto`). Er body'en ikke ProblemDetails, bruges den rå tekst.
- `DeleteSmsAsync` og `DeleteSubscriptionAsync` returnerer `false` ved 404 i stedet for at kaste.
- `Sms:WorkerIntervalSeconds` er reserveret til en kommende SMS-worker og bruges ikke af servicen.
