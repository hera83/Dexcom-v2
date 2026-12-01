# Logs (repository)

**Formål:** Søger read-only i de logs, Serilog skriver til `log.db`.
**Brug det når:** opgaven skal læse eller vise logs, fx `GET /Logs/Search`.
**Brug det ikke til:** at skrive logs (brug `ILogger<T>`) eller at rydde op i log-databasen (det gør `LogCleanupWorker`).
**Tabeller/filer:** tabellen `Logs` i `app_dbs/log.db` (ikke `app.db`). Sti og connection string kommer fra `LogDatabaseSettings`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(SearchLogsDto search)` | Filtrerer på `Level` (præcis), `Text` (delstreng i den renderede besked, `%` og `_` søges bogstaveligt) og UTC-intervallet `FromUtc` (inklusiv) til `ToUtc` (eksklusiv). Nyeste først med paging: `Page` mindst 1 og `PageSize` mellem 1 og `MaxPageSize` (500). Findes `log.db` ikke, returneres et tomt resultat. |

## Faldgruber
- Repositoriet bruger ADO.NET (`Microsoft.Data.Sqlite`) og ikke EF Core, fordi tabellen ejes af Serilog-sinken. Derfor mapper `LogMapper` fra en `SqliteDataReader` og har ingen `ToDtoExpression`.
- Forbindelsen åbnes read-only (`LogDatabaseSettings.ReadOnlyConnectionString`). Skriv aldrig i `log.db` (se `logging.md`).
- `Timestamp` er UTC-tekst (`yyyy-MM-ddTHH:mm:ss.fff`). Tidsgrænserne omregnes til UTC og formateres med `InvariantCulture`, så tekst-sammenligningen svarer til tids-sammenligning.
- Sinken skriver i batches, så de allernyeste linjer kan mangle i et par sekunder.
- `LIKE` skelner kun mellem store og små bogstaver uden for a-z (fx æ/Æ).
