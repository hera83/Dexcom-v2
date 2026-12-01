# Oversigt

Dexcom v2 holder styr på en families medlemmer, der bærer en Dexcom-sensor (CGM), og deres glukoseværdier. API-nøglen, du er forbundet med, er familien. Du ser og ændrer kun din egen families medlemmer.

## Begreber

| Begreb | Betydning | Tools | Guide-emne |
|---|---|---|---|
| Medlem | En person i familien med sin egen Dexcom-konto. Har status `Active` (værdierne hentes) eller `Passive` (Dexcom afviser login). | `family_get_all`, `family_get_by_id`, `family_update`, `family_delete` | `family` |
| Glukoseværdi | En måling i mmol/L med tidspunkt og trendpil. Sensoren måler hvert 5. minut. | `family_get_values` | `family` |
| Statistik | Time in Range, tid under og over, gennemsnit, variation og estimeret HbA1c for en periode. | `family_get_statistics` | `family` |
| Følger | En person, der ser et medlems værdier og får alarmer i appen Dexcom Follow, fx en forælder. | `follow_get_followers`, `follow_invite`, `follow_delete` | `follow` |

## Sammenhænge
- Hvert medlem har ét id (GUID) fra `family_get_all`. Det er `id` i `family_*` og `familyMemberId` i `follow_*`.
- API'et henter selv medlemmernes nye værdier fra Dexcom og gemmer dem. Dexcom giver højst det seneste døgn, så ældre huller kan ikke fyldes.
- Følgerne gemmes ikke i API'et. `follow_*` læser og ændrer dem direkte hos Dexcom med medlemmets gemte login.
- Et passivt medlem får ingen nye værdier, og `follow_*` giver 409. Et nyt login gives af en person via API'et, aldrig via MCP.
- Medlemmer oprettes og får nyt login via API'et, fordi det kræver Dexcom-adgangskoden, som ikke må sendes gennem en AI-model.

## Prompts
Brugeren kan vælge disse arbejdsgange i klienten. De samme trin står i guide-emnerne.

| Prompt | Arbejdsgang |
|---|---|
| `family_status` | Familiens status lige nu: seneste værdi og trend pr. medlem. |
| `family_report` | Rapport for ét medlem over en periode (statistik og forløb). |
| `follow_invite_follower` | Invitér en følger efter tjek og bekræftelse. |
| `follow_remove_follower` | Fjern en følger efter bekræftelse. |
