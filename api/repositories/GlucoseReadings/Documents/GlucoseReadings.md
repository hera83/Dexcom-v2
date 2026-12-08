# GlucoseReadings (repository)

**Formål:** Familiemedlemmernes glukoseværdier, hentet fra Dexcom Share og gemt i appens egen database.
**Brug det når:** opgaven skal gemme eller læse et medlems værdier.
**Brug det ikke til:** at hente værdier fra Dexcom (det er Dexcom-servicen, via `FamilyMemberManager`) eller medlemmernes login og status (det er `FamilyMembers`).
**Tabeller/filer:** `GlucoseReadings` (`FamilyMemberId` → `FamilyMembers`, cascade delete). Unikt index på `(FamilyMemberId, TimestampUtc)`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `AddMissingAsync(Guid familyMemberId, IReadOnlyCollection<CreateGlucoseReadingDto> readings)` | Gemmer de værdier, hvis tidspunkt medlemmet ikke har i forvejen, og giver antallet af nye værdier. |
| `GetTimestampsSinceAsync(Guid familyMemberId, DateTime fromUtc)` | Tidspunkterne for medlemmets værdier fra og med `fromUtc`, ældste først. Til synkroniseringens hulsøgning. |
| `GetByMemberAsync(Guid familyMemberId, DateTime fromUtc, DateTime toUtc)` | Medlemmets værdier fra og med `fromUtc` til (men ikke med) `toUtc`, ældste først. |
| `GetStatisticsAsync(Guid familyMemberId, DateTime fromUtc, DateTime toUtc, int lowMgdl, int highMgdl)` | Optællingen i perioden, lavet i SQL: antal, antal under `lowMgdl`, fra og med `lowMgdl` til og med `highMgdl` og over `highMgdl`, sum, kvadratsum, minimum og maksimum (`GlucoseStatisticsDto`, alt i mg/dL). Uden værdier er `Count` 0. |

## Faldgruber
- **Værdier i mg/dL:** `ValueMgdl` er præcis Dexcoms tal. Omregningen til mmol/L sker først ved visning (`extensions/GlucoseUnitHelper`). Grænser i mmol/L skal derfor laves om til mg/dL-heltal, før de sendes til `GetStatisticsAsync` (`LowestMgdlAtOrAbove` og `HighestMgdlAtOrBelow`).
- **Periodens grænser:** `fromUtc` er med, `toUtc` er ikke med, ligesom i log-søgningen.
- **Tidspunktet** er Dexcoms `WT` i UTC og er nøglen til en måling: samme tidspunkt gemmes aldrig to gange, så et kald, der overlapper det forrige, er ufarligt.
- **Trend** er gemt som tekst (`Flat`, `SingleUp` …, eller `Unknown`).
- Værdierne slettes kun sammen med medlemmet eller familiens nøgle. Der er ingen oprydning efter alder (ca. 105.000 rækker pr. medlem om året).
