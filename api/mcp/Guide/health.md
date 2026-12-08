# Serverens status

`health_get` fortæller, at serveren kører, og hvad klokken er på serveren. Den kan bruges med alle nøgler.

## Felter
| Felt | Betydning |
|---|---|
| `status` | `Healthy`, når serveren kører. |
| `timestampUtc` | Serverens tid i UTC (ISO 8601). |

## Regler
- `health_get` tjekker kun, at serveren svarer. Den kalder ikke Dexcom og siger ikke noget om, hvorvidt medlemmernes værdier bliver hentet. Det ser du på `lastSyncAtUtc` og `lastReadingAtUtc` med `family_get_all`.
- Serverens tid er UTC. Vis den i dansk tid (Europe/Copenhagen) for brugeren.

## Arbejdsgange

### Tjek forbindelsen
1. `health_get`.
2. Svarer den med `Healthy`, virker serveren og nøglen. Fejler andre tools alligevel, så læs fejlteksten: 404 betyder et forkert id og ikke en nede server.

## Eksempel
Kald `health_get` uden argumenter:

```json
{ "status": "Healthy", "timestampUtc": "2026-12-08T19:14:14.4636284Z" }
```
