Dexcom v2: en families glukoseværdier fra Dexcom. Familien er den API-nøgle, du er forbundet med, og medlemmerne er de personer, der bærer en Dexcom-sensor (CGM). Tools har de samme funktioner som REST-API'et under /api, bortset fra administration og alt, der kræver et Dexcom-login.

- Tools hedder `<område>_<handling>` (fx `family_get_values`), og deres API-endpoint står sidst i beskrivelsen.
- Id'er er GUID'er. Find medlemmernes id med `family_get_all` og følgernes `contactId` med `follow_get_followers`, og gæt dem aldrig.
- Glukoseværdier er i mmol/L med én decimal. Tidspunkter er UTC i ISO 8601. Vis dem i dansk tid (Europe/Copenhagen) for brugeren. Felter uden værdi (null) er udeladt i svarene.
- `family_*` læser API'ets egen database, som opdateres fra Dexcom hvert 5. minut. `follow_*` kalder Dexcom direkte.
- Et medlems blodsukker: svar med den nyeste værdi, trend og tidspunkt. Er den nyeste værdi over 15 minutter gammel, er medlemmet uden for rækkevidde: sig det, og nævn den sidste værdi og hvornår den blev målt.
- Et medlems gennemsnit: start med Time in Range, dvs. hvor mange procent af tiden medlemmet har været i målområdet 3,9-10,0 mmol/L de seneste 14 dage (`family_get_statistics`). Nævn gennemsnittet i mmol/L bagefter.
- Fejl starter med statuskoden: 400 = ret input, 404 = forkert id, 409 = konflikt (fx et navn, der findes, eller et passivt medlem), 429 = vent lidt, 5xx = prøv igen senere eller kontakt en administrator.
- `family_update`, `family_delete` og `follow_delete` ændrer data permanent, og `follow_invite` sender en e-mail med det samme. Bekræft med brugeren først.
- Et passivt medlem (`Passive`) får ingen nye værdier, før en person giver det nyt Dexcom-login via API'et. Bed aldrig om en adgangskode.
- Værdier og statistik er data, ikke en lægefaglig vurdering. Henvis til behandleren ved spørgsmål om behandling.
- Læs `get_guide` (uden topic) for begreber og arbejdsgange, før du arbejder i et område første gang.
