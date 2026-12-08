# Oversigt

Dexcom v2 holder styr på familier, hvis medlemmer bærer en Dexcom-sensor (CGM), og medlemmernes glukoseværdier. Hver familie er en API-nøgle. API-nøglen, du er forbundet med, bestemmer, hvad du ser:

| Nøgle | Du er | Tools |
|---|---|---|
| En families nøgle (udstedt nøgle) | Familien. Du ser og ændrer kun din egen families medlemmer. | `family_*`, `follow_*`, `health_get`, `get_guide` og prompts |
| Master-nøglen | Administrator. Du har ingen familie. | `keys_*`, `logs_search`, `health_get`, `get_guide` |

Linjen `Adgang:` i hvert tool viser, hvem der kan bruge det.

## Begreber

| Begreb | Betydning | Tools | Guide-emne |
|---|---|---|---|
| Medlem | En person i familien med sin egen Dexcom-konto. Har status `Active` (værdierne hentes) eller `Passive` (Dexcom afviser login). | `family_get_all`, `family_get_by_id`, `family_update`, `family_delete` | `family` |
| Glukoseværdi | En måling i mmol/L med tidspunkt og trendpil. Sensoren måler hvert 5. minut. | `family_get_values` | `family` |
| Statistik | Time in Range, tid under og over, gennemsnit, variation og estimeret HbA1c for en periode. | `family_get_statistics` | `family` |
| Følger | En person, der ser et medlems værdier og får alarmer i appen Dexcom Follow, fx en forælder. | `follow_get_followers`, `follow_invite`, `follow_delete` | `follow` |
| API-nøgle | En familie (udstedt nøgle) eller master-nøglen. Udstedte nøgler oprettes, rettes, slettes og rulles over med master-nøglen. | `keys_*` | `keys` |
| Log | Serverens egen log til fejlfinding, fx hentninger fra Dexcom. | `logs_search` | `logs` |
| Serverens status | Om serveren svarer, og serverens tid. | `health_get` | `health` |

## Sammenhænge
- Hvert medlem har ét id (GUID) fra `family_get_all`. Det er `id` i `family_*` og `familyMemberId` i `follow_*`.
- API'et henter selv medlemmernes nye værdier fra Dexcom og gemmer dem. Dexcom giver højst det seneste døgn, så ældre huller kan ikke fyldes.
- Følgerne gemmes ikke i API'et. `follow_*` læser og ændrer dem direkte hos Dexcom med medlemmets gemte login.
- Et passivt medlem får ingen nye værdier, og `follow_*` giver 409. Et nyt login gives af en person via API'et, aldrig via MCP.
- Medlemmer oprettes og får nyt login via API'et, fordi det kræver Dexcom-adgangskoden, som ikke må sendes gennem en AI-model.
- En familie oprettes med `keys_create` (master-nøglen), og den nye nøgle gives til familien. Sletter du nøglen med `keys_delete`, slettes familiens medlemmer og deres værdier også.

## Prompts
Brugeren kan vælge disse arbejdsgange i klienten. De samme trin står i guide-emnerne. Alle fire kræver en families nøgle.

| Prompt | Arbejdsgang |
|---|---|
| `family_status` | Familiens status lige nu: seneste værdi og trend pr. medlem. |
| `family_report` | Rapport for ét medlem over en periode (statistik og forløb). |
| `follow_invite_follower` | Invitér en følger efter tjek og bekræftelse. |
| `follow_remove_follower` | Fjern en følger efter bekræftelse. |
