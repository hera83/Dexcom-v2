# ApiKeys (repository)

**Formål:** Opretter, henter, opdaterer, fornyer (rollover) og sletter standard-nøgler. De sendes som `x-api-key` på `/api` og som `Authorization: Bearer` på `/mcp` (samme nøgle og samme opslag).
**Brug det når:** opgaven handler om standard-nøglerne i appens egen database, fx administration via `KeysController` eller opslag i `ApiKeyAuthenticationHandler`.
**Brug det ikke til:** master-nøglen (den står i `ApiKeys:MasterKey` i konfigurationen) eller nøgler til eksterne systemer (dem ejer servicen).
**Tabeller/filer:** `ApiKeys`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle nøgler sorteret efter navn. |
| `GetByIdAsync(Guid id)` | Én nøgle, eller `null` hvis den ikke findes. |
| `GetValidByHashAsync(string keyHash)` | Den aktive, ikke-udløbne nøgle med dette SHA-256-hash, ellers `null`. Bruges kun af `ApiKeyAuthenticationHandler`. |
| `CreateAsync(CreateApiKeyDto dto)` | Laver en rå nøgle med `ApiKeyGenerator`, gemmer hash og preview og returnerer `IssuedApiKeyDto` med nøglen og den rå værdi. |
| `UpdateAsync(Guid id, UpdateApiKeyDto dto)` | Opdaterer navn, aktiv-status, kontakt og udløb. Den opdaterede nøgle, eller `null` hvis den ikke findes. |
| `RolloverAsync(Guid id)` | Giver nøglen en ny rå værdi (nyt hash og preview) og sætter `RolledOverAtUtc`. `IssuedApiKeyDto`, eller `null` hvis den ikke findes. Den gamle værdi virker ikke længere. |
| `DeleteAsync(Guid id)` | Sletter nøglen. `false` hvis den ikke findes. |

## Faldgruber
- Den rå nøgle findes kun i `IssuedApiKeyDto` fra `CreateAsync` og `RolloverAsync`. Den gemmes aldrig, så kalderen skal give den videre med det samme.
- `ApiKeyDto` indeholder ikke hashet. Det forlader aldrig repositoriet.
- `UpdateAsync` returnerer den opdaterede nøgle i stedet for `bool`, fordi kalderen skal bruge den i svaret. `null` betyder "ikke fundet".
