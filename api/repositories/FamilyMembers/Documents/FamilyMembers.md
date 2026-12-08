# FamilyMembers (repository)

**Formål:** Familiernes medlemmer (Dexcom-brugere) med krypteret Dexcom-login, session, status og hvor langt hentningen fra Dexcom er nået.
**Brug det når:** opgaven handler om en families medlemmer i appens egen database, fx `FamilyController` eller synkroniseringen af glukoseværdier.
**Brug det ikke til:** glukoseværdierne (det er `GlucoseReadings`) eller kald til Dexcom (det er Dexcom-servicen, via `FamilyMemberManager`).
**Tabeller/filer:** `FamilyMembers`. Familien er en standard-nøgle (`ApiKeyId` → `ApiKeys`, cascade delete).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllInFamilyAsync(Guid apiKeyId)` | Familiens medlemmer sorteret efter navn. |
| `GetInFamilyAsync(Guid apiKeyId, Guid id)` | Ét medlem i familien, eller `null`, hvis det ikke findes eller hører til en anden familie. |
| `GetByIdAsync(Guid id)` | Ét medlem uanset familie, eller `null`. Kun til manager og worker. |
| `GetCredentialsAsync(Guid id)` | Det dekrypterede login (`AccountName`, `Password`), konto-id'et og den seneste session, eller `null`. Kun til manageren. |
| `NameExistsInFamilyAsync(Guid apiKeyId, string name, Guid? exceptId)` | Om familien har et (andet) medlem med navnet. |
| `DexcomAccountExistsAsync(Guid dexcomAccountId)` | Om Dexcom-kontoen allerede er medlem af en familie. |
| `CreateAsync(CreateFamilyMemberDto dto)` | Opretter et aktivt medlem og krypterer login og session. |
| `UpdateAsync(Guid id, UpdateFamilyMemberDto dto)` | Retter navnet og evt. login. Med `SessionId` gemmes den nye session, og medlemmet bliver aktivt. `null`, hvis medlemmet ikke findes. |
| `UpdateSyncStateAsync(Guid id, UpdateFamilyMemberSyncStateDto dto)` | Gemmer `LastReadingAtUtc`, `LastSyncAtUtc`, `NextSyncAtUtc` og evt. `LastGapCheckAtUtc` efter en hentning. `false`, hvis medlemmet ikke findes. |
| `PostponeSyncAsync(Guid id, DateTime nextSyncAtUtc)` | Udskyder næste hentning, fx efter en fejl. `false`, hvis medlemmet ikke findes. |
| `SetSessionAsync(Guid id, Guid sessionId, DateTime loginAtUtc)` | Gemmer en ny session efter et godkendt login og sætter `LastLoginAttemptAtUtc`. Et passivt medlem bliver aktivt. |
| `SetPassiveAsync(Guid id, FamilyMemberStatusReason reason, DateTime loginAttemptAtUtc)` | Gør medlemmet passivt med årsagen, sletter sessionen og sætter `LastLoginAttemptAtUtc`. |
| `GetDueForSyncAsync(DateTime nowUtc, DateTime passiveRetryBeforeUtc)` | Id'erne på aktive medlemmer med `NextSyncAtUtc` ≤ `nowUtc` og passive medlemmer med `LastLoginAttemptAtUtc` ≤ `passiveRetryBeforeUtc`, sorteret efter `NextSyncAtUtc`. Kun medlemmer, hvis nøgle er aktiv og ikke udløbet. |
| `DeleteInFamilyAsync(Guid apiKeyId, Guid id)` | Sletter medlemmet og (via cascade delete) dets værdier. `false`, hvis det ikke findes i familien. |

## Faldgruber
- **Kryptering:** `AccountNameEncrypted`, `PasswordEncrypted` og `SessionIdEncrypted` krypteres med `ISecretProtector` (AES-GCM, nøglen i `Family:EncryptionKey`). Klarteksten findes kun i Dto'erne og må aldrig logges.
- **Ingen projektion direkte til Dto'en:** brugernavnet kan ikke dekrypteres i SQL. `FamilyMemberMapper.ToDtoColumnsExpression` henter derfor kolonnerne (uden adgangskode og session) som en `FamilyMember`, og `ToDto(protector)` dekrypterer i hukommelsen. Det afviger fra skabelonen i `repositories.md` regel 13.
- **Ny nøgle:** kan en værdi ikke dekrypteres (fx fordi `Family:EncryptionKey` er skiftet), bliver feltet `null` i stedet for en fejl. Så virker `GetAll` stadig, og medlemmet kan få sit login igen med `Update`.
- **Navnet** har collation `NOCASE`, så det er unikt i familien uden forskel på store og små bogstaver, men kun for a-z (ikke æ, ø og å).
- **Én konto, ét medlem:** `DexcomAccountId` er unik i hele tabellen, så samme Dexcom-konto aldrig hentes to gange.
- **Tidspunkter** er UTC og læses som `DateTimeKind.Utc` (value converter i `FamilyMemberConfiguration`).
