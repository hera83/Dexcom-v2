# Familiens medlemmer, værdier og statistik

Et medlem er en person i familien, som bærer en Dexcom-sensor (CGM) og har sin egen Dexcom-konto. API'et henter selv medlemmets glukoseværdier fra Dexcom og gemmer dem, så `family_get_values` og `family_get_statistics` læser API'ets egne data og ikke kalder Dexcom.

## Felter

### Medlem (`family_get_all`, `family_get_by_id`, `family_update`)
| Felt | Betydning | Regler |
|---|---|---|
| `id` | Medlemmets id (GUID). | Bruges som `id` i `family_*` og som `familyMemberId` i `follow_*`. |
| `name` | Navnet i familien, fx Emma. | Påkrævet, højst 200 tegn, unikt i familien (store og små bogstaver tæller ikke). Kan rettes med `family_update`. |
| `accountName` | Medlemmets Dexcom-brugernavn, e-mail eller telefonnummer. | Udeladt, hvis det ikke kan læses. Kan ikke ændres via MCP. |
| `status` | `Active`: værdierne hentes. `Passive`: Dexcom afviser login, og der hentes ingen nye værdier. | |
| `statusReason` | Kun for `Passive`: `InvalidCredentials` (forkert login, fx ny adgangskode), `AccountLocked` (kontoen er låst efter for mange forkerte forsøg) eller `CredentialsUnreadable` (det gemte login kan ikke læses). | |
| `lastReadingAtUtc` | Tidspunktet for den nyeste gemte værdi (UTC). | |
| `lastSyncAtUtc` | Den sidste vellykkede hentning fra Dexcom (UTC). | |

### Glukoseværdi (`family_get_values`)
| Felt | Betydning |
|---|---|
| `timestampUtc` | Målingens tidspunkt (UTC). |
| `value` | Værdien i mmol/L med én decimal (Dexcoms mg/dL divideret med 18). |
| `trend` | Trendpilen: `DoubleUp` (stiger hurtigt), `SingleUp` (stiger), `FortyFiveUp` (stiger langsomt), `Flat` (stabil), `FortyFiveDown` (falder langsomt), `SingleDown` (falder), `DoubleDown` (falder hurtigt). `NotComputable`, `RateOutOfRange`, `None` og `Unknown` betyder, at Dexcom ikke kunne beregne en retning. |

### Statistik (`family_get_statistics`)
| Felt | Betydning |
|---|---|
| `inRangePercent` | Time in Range: andelen af tiden fra og med `low` til og med `high`. |
| `belowRangePercent`, `aboveRangePercent` | Andelen af tiden under `low` og over `high`. |
| `readingCount`, `expectedReadingCount`, `coveragePercent` | Antal værdier, antal mulige (én pr. 5 minutter frem til nu) og dækningen i procent. |
| `average`, `standardDeviation`, `minimum`, `maximum` | Gennemsnit, spredning, laveste og højeste værdi i mmol/L. |
| `coefficientOfVariationPercent` | Variationskoefficienten: spredningen i procent af gennemsnittet. Under 36 % regnes som stabilt. |
| `gmiPercent`, `gmiMmolPerMol` | Estimeret HbA1c (GMI) ud fra gennemsnittet, i % og i mmol/mol (den danske enhed). Et estimat, ikke en blodprøve. |

## Regler
- **Perioder:** `fromUtc` er fra og med og `toUtc` til men ikke med, begge i UTC (ISO 8601). Uden `toUtc` slutter perioden nu. `family_get_values` har standard det seneste døgn og højst 31 dage. `family_get_statistics` har standard de seneste 14 dage og højst 90 dage. Udelad `request` for standarden.
- **Grænser i statistikken:** `low` og `high` i mmol/L, standard 3.9 og 10.0, begge 2.0-25.0, og `low` skal være mindre end `high`. Grænserne sammenlignes med den afrundede værdi (én decimal), så 3.9-10.0 svarer præcis til 70-180 mg/dL.
- **Procenterne** regnes ud fra antallet af målinger, og hver måling tæller 5 minutter. Uden værdier i perioden er `readingCount` 0, og de øvrige tal er udeladt. Er `coveragePercent` lav (fx under 70 %), bygger tallene på få målinger. Sig det til brugeren.
- **Hvor nye er værdierne?** Sensoren måler hvert 5. minut. API'et spørger Dexcom ca. 6 minutter efter den nyeste værdi og hvert 30. sekund, hvis den næste er forsinket. Er den nyeste værdi mere end 20 minutter gammel (fx sensorskift, eller telefonen er slukket eller uden forbindelse), spørger API'et sjældnere.
- **Kun det seneste døgn:** Dexcom giver højst de seneste 24 timer. Værdier, der ikke blev hentet inden for et døgn, kan ikke hentes senere.
- **Passive medlemmer:** API'et prøver selv at logge ind igen hver 6. time. Ellers skal en person give medlemmet nyt login med `Family/UpdateLogin` i API'et. Det kan ikke gøres via MCP, og du skal aldrig bede om en adgangskode.
- **`family_update`** retter kun navnet og kalder ikke Dexcom.
- **`family_delete`** fjerner medlemmet og alle gemte værdier permanent. Dexcom-kontoen og dens følgere ændres ikke. Medlemmet kan kun tilføjes igen af en person via API'et, og så kan kun det seneste døgn hentes igen. Bekræft altid med brugeren først.
- **Ingen behandlingsråd:** værdierne og statistikken er data. Internationale anbefalinger for mange med type 1-diabetes er mere end 70 % af tiden i 3.9-10.0 og mindre end 4 % under 3.9, men de personlige mål aftales med behandleren.

## Arbejdsgange

### Seneste værdi for et medlem ("Hvad er Emmas blodsukker?")
1. `family_get_all`: find medlemmets id og status. Er status `Passive`, så sig, at medlemmets Dexcom-login ikke virker, og at der derfor ikke kommer nye værdier.
2. `family_get_values` med id'et og `fromUtc` = en time siden. Er `items` tom, så hent det seneste døgn (uden `request`).
3. Den sidste værdi i `items` er den nyeste. Vis værdi, trendpil og tidspunkt i dansk tid.
4. Er den nyeste værdi mere end 15 minutter gammel, er medlemmet **uden for rækkevidde**: sig det med de ord, og nævn den sidste værdi og hvornår den blev målt. Det sker fx, når telefonen er væk fra sensoren, er slukket eller er uden forbindelse, eller ved sensorskift.

Prompten `family_status` gør det for hele familien.

### Gennemsnit ("Hvad er Emmas gennemsnit?")
1. `family_get_all`: find medlemmets id.
2. `family_get_statistics` uden `request` (de seneste 14 dage, 3.9-10.0 mmol/L).
3. Start svaret med Time in Range: hvor mange procent af tiden medlemmet har været i målområdet (`inRangePercent`). Nævn derefter gennemsnittet i mmol/L (`average`) og evt. tid under og over.
4. Er `coveragePercent` lav, så sig, at tallene bygger på få målinger.

### Rapport for en periode
1. `family_get_all`: find medlemmets id.
2. `family_get_statistics` med perioden og evt. egne grænser.
3. Tjek `coveragePercent`, og beskriv Time in Range, tid under og over, gennemsnit, variation og estimeret HbA1c.
4. Brug `family_get_values` for et enkelt døgn, hvis forløbet skal beskrives nærmere (højst 31 dage ad gangen).

Prompten `family_report` gør det samme.

### Ret et navn
1. `family_get_all`: find medlemmets id, og tjek, at det nye navn ikke er brugt.
2. `family_update` med id'et og `{ "name": "<nyt navn>" }`.

## Eksempel
Kald `family_get_values` med `{ "id": "01a1c9d6-…", "request": { "fromUtc": "2026-11-11T07:00:00Z", "toUtc": "2026-11-11T08:00:00Z" } }`:

```json
{
  "memberId": "01a1c9d6-…",
  "fromUtc": "2026-11-11T07:00:00Z",
  "toUtc": "2026-11-11T08:00:00Z",
  "unit": "mmol/L",
  "count": 12,
  "items": [
    { "timestampUtc": "2026-11-11T07:03:56.35Z", "value": 6.4, "trend": "Flat" },
    { "timestampUtc": "2026-11-11T07:08:56.4Z", "value": 6.6, "trend": "FortyFiveUp" }
  ]
}
```
