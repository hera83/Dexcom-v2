# Log-søgning

`logs_search` søger i serverens egen log. Den bruges til fejlfinding, fx når et medlems værdier ikke bliver hentet, eller et kald fejler. `logs_search` kan kun bruges med master-nøglen.

## Filtre (`request`)
| Felt | Betydning | Regler |
|---|---|---|
| `level` | Præcist niveau: `Information`, `Warning`, `Error` eller `Fatal`. | Valgfri. Skal stå præcis sådan. |
| `text` | Tekst, som beskeden skal indeholde. | Valgfri. Store og små bogstaver tæller ikke (kun a-z). `%` og `_` søges bogstaveligt. |
| `fromUtc` | Fra og med dette tidspunkt (UTC, ISO 8601). | Valgfri. |
| `toUtc` | Til, men ikke med, dette tidspunkt (UTC). | Valgfri. |
| `page` | Sidenummer. | Mindst 1. Standard 1. |
| `pageSize` | Linjer pr. side. | 1-500. Standard 50. |

Send `request` som `{}` for de nyeste 50 linjer.

## Svar
| Felt | Betydning |
|---|---|
| `items` | Linjerne på siden, **nyeste først**: `id`, `timestampUtc`, `level`, `message`, evt. `exception` (med stack trace) og `properties` (som JSON). |
| `totalCount` | Antal linjer, der matcher, i alt. |
| `page`, `pageSize` | Siden og dens størrelse. Er `page` × `pageSize` mindre end `totalCount`, er der flere sider. |

## Regler
- Tider er UTC. Omregn brugerens tidspunkter fra dansk tid (Europe/Copenhagen) til UTC, før du søger, og vis resultaterne i dansk tid.
- Loggen har et størrelsesloft, så de ældste linjer slettes, når den bliver for stor. Den er ikke et komplet arkiv.
- Loggen kan indeholde id'er og navne. Vis kun det, brugeren har brug for.
- Nyttige søgetekster: `Family sync` (hver hentning fra Dexcom med antal værdier), `Dexcom` (fejl fra Dexcom) og `Unhandled exception` (uventede fejl i API'et og i MCP-tools).

## Arbejdsgange

### Find fejl omkring et tidspunkt
1. Omregn tidspunktet til UTC, og vælg et vindue, fx 15 minutter før og efter.
2. `logs_search` med `level` `Error`, `fromUtc` og `toUtc`.
3. Er der ingen, så søg igen med `level` `Warning`, eller uden `level`.
4. Vis tid (dansk), niveau og besked, og forklar `exception` kort, hvis den er med.

### Hvorfor kommer et medlems værdier ikke?
1. `logs_search` med `text` `Family sync` og evt. medlemmets id, de seneste timer.
2. Se, om hentningerne giver værdier, eller om der er fejl fra Dexcom.

## Eksempel
Kald `logs_search` med `{ "request": { "level": "Error", "fromUtc": "2026-12-08T07:45:00Z", "toUtc": "2026-12-08T08:15:00Z", "pageSize": 20 } }`:

```json
{
  "items": [
    { "id": 48211, "timestampUtc": "2026-12-08T08:02:11.123Z", "level": "Error", "message": "Unhandled exception while processing GET /api/Family/GetAll" }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 20
}
```
