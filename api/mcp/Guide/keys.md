# API-nøgler

API-nøglen bestemmer, hvad en klient kan, både i REST-API'et og i MCP. Der er to slags:

- **Master-nøglen** står i serverens konfiguration og kan ikke ses eller ændres her. Den er til administration: nøgler (`keys_*`) og log-søgning (`logs_search`). Den er ikke en familie og kan ikke bruge `family_*` og `follow_*`.
- **Udstedte nøgler** (standard-nøgler) oprettes med `keys_create`. **En udstedt nøgle er en familie**, og nøglens navn er familiens navn. Med den ser familien sine medlemmer, værdier og følgere (`family_*` og `follow_*`), men ikke administrationen.

`keys_*` kan kun bruges med master-nøglen.

## Felter
| Felt | Betydning | Regler |
|---|---|---|
| `id` | Nøglens id (GUID). | Bruges i de andre `keys_*`-tools. |
| `name` | Nøglens navn, dvs. familiens navn. | Påkrævet, højst 200 tegn. |
| `key` | Den rå nøgle. | Kun i svaret fra `keys_create` og `keys_rollover`, og kun den ene gang. Gemmes aldrig. |
| `keyPreview` | Nøglens første 12 tegn, så den kan genkendes. | |
| `isActive` | Om nøglen virker. `false` slår den fra uden at slette den. | |
| `contactName`, `contactNote` | Kontaktperson og note. | Valgfri, højst 200 og 1000 tegn. |
| `expiresAtUtc` | Hvornår nøglen holder op med at virke (UTC). | Valgfri. Uden værdi udløber den aldrig. Et tidspunkt med offset (fx `+01:00`) omregnes til UTC, og et uden tidszone regnes som UTC. |
| `rolledOverAtUtc` | Hvornår nøglen sidst fik en ny værdi med `keys_rollover` (UTC). | |
| `createdAtUtc`, `updatedAtUtc` | Hvornår nøglen blev oprettet og sidst ændret (UTC). | |

## Regler
- **Den rå nøgle vises kun én gang**, i svaret fra `keys_create` og `keys_rollover`. Giv den direkte til brugeren, og gentag den ikke senere i samtalen. Kan den ikke findes igen, så lav en rollover.
- **Familien bruger nøglen** i headeren `x-api-key` på `/api` og som `Authorization: Bearer <nøgle>` på `/mcp`. Det er den samme nøgle begge steder.
- **Ændringer virker med det samme** i både API'et og MCP: en nøgle, der slås fra (`isActive` `false`), udløber, slettes eller rulles over, kan ikke bruges mere.
- **`keys_update` overskriver alle felter.** Hent nøglen med `keys_get_by_id` først, og send de felter, der ikke skal ændres, uændret med.
- **`keys_delete` sletter familien.** Familiens medlemmer og alle deres gemte glukoseværdier slettes også, og det kan ikke fortrydes. Medlemmernes Dexcom-konti og følgere ændres ikke. Skal familien kun lukkes midlertidigt, så slå nøglen fra med `keys_update` i stedet. Bekræft altid med brugeren først.
- **`keys_rollover`** giver nøglen en ny værdi. Familien og medlemmerne er uændrede, men den gamle værdi holder op med at virke med det samme, så familiens klienter skal have den nye.

## Arbejdsgange

### Udsted en nøgle (opret en familie)
1. `keys_get_all`: tjek, at familien ikke allerede har en nøgle.
2. `keys_create` med `{ "name": "<familiens navn>" }` og evt. `contactName`, `contactNote` og `expiresAtUtc`.
3. Giv den rå nøgle fra feltet `key` direkte til brugeren, og sig, at den kun vises denne ene gang. Medlemmerne tilføjes af familien via API'et (`Family/Create`), fordi det kræver medlemmets Dexcom-adgangskode.

### Rul en nøgle over
1. `keys_get_all`: find nøglens id.
2. Få brugerens bekræftelse: den gamle værdi holder op med at virke med det samme.
3. `keys_rollover` med id'et.
4. Giv den nye rå nøgle fra feltet `key` direkte til brugeren.

### Slå en nøgle fra
1. `keys_get_by_id`: hent de nuværende felter.
2. `keys_update` med de samme felter og `isActive` `false`.

## Eksempel
Kald `keys_create` med `{ "request": { "name": "Familien Hansen", "contactName": "Mette" } }`:

```json
{
  "id": "019ae1c2-…",
  "name": "Familien Hansen",
  "key": "ak_3f9c…",
  "keyPreview": "ak_3f9c1d2e…",
  "isActive": true,
  "contactName": "Mette",
  "createdAtUtc": "2026-12-08T19:20:00Z",
  "updatedAtUtc": "2026-12-08T19:20:00Z"
}
```
