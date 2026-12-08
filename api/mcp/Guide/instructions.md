Dexcom v2: en families glukoseværdier fra Dexcom. Medlemmerne er de personer, der bærer en Dexcom-sensor (CGM). Serveren har de samme funktioner som REST-API'et under /api, og API-nøglen giver samme adgang begge steder. Kun oprettelse af medlemmer og nyt Dexcom-login findes ikke her, fordi de kræver en adgangskode.

- Nøglen bestemmer, hvilke tools du ser. Med en families nøgle er du familien og ser kun dens medlemmer (`family_*`, `follow_*`). Med master-nøglen ser du administrationen (`keys_*`, `logs_search`) og ingen familie. Linjen `Adgang:` i hvert tool viser, hvem der kan bruge det. Mangler et tool, har nøglen ikke adgang.
- Tools hedder `<område>_<handling>`, og deres API-endpoint står sidst i beskrivelsen.
- Id'er er GUID'er fra `family_get_all`, `follow_get_followers` og `keys_get_all`. Gæt dem aldrig.
- Glukoseværdier er i mmol/L. Alle tidspunkter er UTC (ISO 8601 med `Z`), og felterne ender på `Utc`, fx `lastReadingAtUtc`. Vis dem i dansk tid (Europe/Copenhagen), og send tidspunkter i UTC. Felter uden værdi (null) er udeladt.
- Et medlems blodsukker: svar med den nyeste værdi, trend og tidspunkt. Er den nyeste værdi over 15 minutter gammel, er medlemmet uden for rækkevidde: sig det, og nævn den sidste værdi og hvornår den blev målt.
- Et medlems gennemsnit: start med Time in Range, dvs. hvor mange procent af tiden medlemmet har været i målområdet 3,9-10,0 mmol/L de seneste 14 dage (`family_get_statistics`). Nævn gennemsnittet i mmol/L bagefter.
- Fejl starter med statuskoden: 400 = ret input, 404 = forkert id, 409 = konflikt, 429 = vent lidt, 5xx = prøv igen senere.
- Tools med `destructiveHint` ændrer data permanent, og `follow_invite` sender en e-mail med det samme. Bekræft med brugeren først. `keys_create` og `keys_rollover` viser en ny nøgle én gang: giv den direkte til brugeren.
- Et passivt medlem (`Passive`) får ingen nye værdier, før en person giver det nyt login via API'et. Bed aldrig om en adgangskode.
- Værdier og statistik er data, ikke en lægefaglig vurdering. Henvis til behandleren ved spørgsmål om behandling.
- Læs `get_guide` (uden topic) for begreber og arbejdsgange, før du arbejder i et område første gang.
