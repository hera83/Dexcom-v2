# FamilyMembers (manager)

**Formål:** Familiernes medlemmer på tværs af `FamilyMembers`, `GlucoseReadings` og Dexcom-servicen: login hos Dexcom, hentning af glukoseværdier til `app.db` og følgere på medlemmets Dexcom-konto.
**Brug det når:** et medlem skal oprettes, omdøbes eller have et nyt login, medlemmets værdier skal hentes fra Dexcom (`FamilyController` og `FamilySyncWorker`), eller medlemmets følgere skal ses, inviteres eller slettes (`FollowController`).
**Brug det ikke til:** at hente, liste eller slette medlemmer uden kald til Dexcom (brug `IFamilyMemberRepository` direkte, hybrid-reglen i `managers.md`).
**Tabeller/filer:** `FamilyMembers` og `GlucoseReadings` via repositories. Dexcom Share via `IDexcomService`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `CreateAsync(Guid apiKeyId, CreateMemberDto dto)` | Navnet tjekkes lokalt → login trin 1 → kontoen må ikke være medlem i forvejen → login trin 2 → medlemmet gemmes som aktivt → det seneste døgn hentes med ét kald (1440 minutter, 288 værdier). Udfald: `CreateMemberResult`. |
| `UpdateAsync(Guid apiKeyId, Guid id, UpdateMemberDto dto)` | Retter det, der ikke har med login at gøre (i dag navnet). Intet kald til Dexcom. Udfald: `UpdateMemberResult` (`Success`, `NotFound`, `NameAlreadyExists`). Bruges af `Family/Update`. |
| `UpdateLoginAsync(Guid apiKeyId, Guid id, UpdateMemberLoginDto dto)` | Nyt Dexcom-login: trin 1 og 2, når `AccountName` er sat, ellers kun trin 2 med det gemte konto-id. Medlemmet bliver aktivt, og det manglende fra det seneste døgn hentes. Navnet ændres ikke. Udfald: `UpdateMemberLoginResult`. Intet ændres, hvis login fejler. Bruges kun af `Family/UpdateLogin`. |
| `GetDueForSyncAsync(SyncSettingsDto settings)` | Id'erne på de medlemmer, der skal hentes nu: aktive med `NextSyncAtUtc` ≤ nu og passive, hvis sidste login-forsøg er mindst `PassiveRetryInterval` gammelt. Kun medlemmer, hvis nøgle er aktiv og ikke udløbet. |
| `SyncAsync(Guid memberId, SyncSettingsDto settings)` | Én hentning for ét medlem efter reglerne nedenfor. Udfald: `SyncResult` (`Synced`, `NotFound`, `Passive`, `Failed`, `DexcomUnavailable`). |
| `GetValuesAsync(Guid apiKeyId, Guid memberId, GetValuesDto dto)` | Medlemmets gemte værdier i perioden (mg/dL, ældste først), eller `null`, hvis medlemmet ikke findes i familien. Kalder ikke Dexcom. |
| `GetStatisticsAsync(Guid apiKeyId, Guid memberId, GetStatisticsDto dto)` | Statistik for perioden med grænserne `Low`-`High` i mmol/L (se Statistik), eller `null`, hvis medlemmet ikke findes i familien. Kalder ikke Dexcom. |
| `GetFollowersAsync(Guid apiKeyId, Guid memberId)` | Følgerne og invitationerne på medlemmets Dexcom-konto (Dexcoms Dto'er, persondata). Ét kald. Udfald: `FollowerResult` (`Success`, `MemberNotFound`, `MemberPassive`). |
| `InviteFollowerAsync(Guid apiKeyId, Guid memberId, InviteFollowerDto dto)` | Navnet tjekkes hos Dexcom → kontakten oprettes → invitationen sendes (Dexcom sender e-mailen med det samme). Tre kald. Udfald: `Success` (med kontakt- og subscription-id), `MemberNotFound`, `MemberPassive` eller `ContactNameAlreadyExists`. |
| `DeleteFollowerAsync(Guid apiKeyId, Guid memberId, Guid contactId)` | Følgerlisten hentes, og kontakten slettes kun, hvis den står i listen. To kald. Udfald: `Success`, `MemberNotFound`, `MemberPassive` eller `FollowerNotFound`. |

## Statistik
- Grænserne sammenlignes med den afrundede mmol/L-værdi, brugeren ser (mg/dL / 18 med én decimal). 3.9-10.0 svarer derfor præcis til 70-180 mg/dL. Optællingen sker i databasen (`GetStatisticsAsync` i repositoriet).
- Procenterne (`InRangePercent`, `BelowRangePercent`, `AboveRangePercent`) regnes ud fra antallet af værdier, hvor hver værdi tæller 5 minutter. `ExpectedReadingCount` er antallet af 5-minutters perioder fra `FromUtc` til `ToUtc`, dog højst til nu, og `CoveragePercent` er dækningen (højst 100).
- Gennemsnit, standardafvigelse (for alle værdier), minimum og maksimum er i mmol/L. `CoefficientOfVariationPercent` er standardafvigelsen i procent af gennemsnittet.
- GMI i % = 3,31 + 0,02392 × gennemsnit i mg/dL. GMI i mmol/mol = (GMI i % − 2,15) × 10,929.
- Alle tal har én decimal. Uden værdier i perioden er `ReadingCount` 0, og de øvrige tal er `null`.

## Hentning
- **Kaldets størrelse:** ét kald dækker tiden siden den nyeste gemte værdi: `minutes` = minutter siden + 1 (højst 1440) og `maxCount` = `minutes / 5` rundet op + 1 (højst 288). Normalt er det ca. 7 minutter og 3 værdier. Værdier, der findes i forvejen, gemmes ikke igen.
- **Næste hentning (`NextSyncAtUtc`):** den nyeste værdis tidspunkt + 5 minutter + 1 minut. Er den forventede værdi ikke kommet: om 30 sekunder (nyeste værdi under 20 minutter gammel, dvs. en eller to manglende målinger), om 5 minutter (20-60 minutter) eller om 15 minutter (over 60 minutter eller ingen værdier). Workeren vågner hvert 5. sekund (`Family:WorkerIntervalSeconds`), så tidspunktet rammes inden for få sekunder.
- **Huller:** højst én gang pr. `GapCheckInterval` (standard 60 minutter) ledes der efter huller (mere end 7,5 minutter mellem to værdier) i de seneste 24 timer. Et hul tæller kun i 3 timer efter, at det sluttede, fordi sensorens gemte værdier kommer til Share, når telefonen får forbindelse igen. Findes et hul, starter det almindelige kald ved hullet i stedet for ved den nyeste værdi. Det er stadig ét kald.
- **Session:** den gemte session genbruges. Der logges kun ind (trin 2 med det gemte konto-id, ét kald), når der ingen session er, eller når Dexcom svarer `SessionExpired`. Så logges der ind én gang, og kaldet prøves én gang til.
- **Login afvist:** `InvalidCredentials` eller `AccountLocked` gør medlemmet passivt med årsagen og sletter sessionen. Kan det gemte login ikke dekrypteres, bliver medlemmet passivt med `CredentialsUnreadable` uden kald til Dexcom.
- **Passive medlemmer:** ét login-forsøg pr. `PassiveRetryInterval` (standard 6 timer). Lykkes det, bliver medlemmet aktivt og hentes med det samme.
- **Dexcom nede** (`Unavailable`: kan ikke nås, timeout eller 429): `DexcomUnavailable`, intet ændres. Workeren holder pause med alle kald.
- **Andre Dexcom-fejl:** logges, og `NextSyncAtUtc` sættes 5 minutter frem (`Failed`).
- **Efter et login i `Create` og `UpdateLogin`:** fejler hentningen, er medlemmet stadig gemt, og `ImportedReadings` er 0.
- Hver hentning logger medlemmets id, `minutes`, `maxCount`, om det var et hulkald, antal modtagne og nye værdier og næste tidspunkt.

## Følgere (`FamilyMemberManager.Followers.cs`)
- **Session:** som i synkroniseringen genbruges den gemte session. Mangler den, logges der ind (trin 2 med det gemte konto-id), og ved `SessionExpired` logges der ind én gang, og kaldet prøves én gang til. Afvises login, bliver medlemmet passivt med årsagen. Kun det første kald i en metode kan give et nyt login. De næste kald bruger samme session, så en kontakt aldrig oprettes to gange.
- **Passivt medlem:** giver `MemberPassive` uden login-forsøg, så et afvist login ikke prøves igen (kontolås).
- **Navne trimmes:** kontaktnavn, e-mail og visningsnavn trimmes, før de tjekkes og sendes, fordi Dexcom ser `Anne` og `Anne ` som to navne. Uden visningsnavn bruges medlemmets navn.
- **Halve følgere:** en kontakt uden invitation kan ikke ses i følgerlisten. Fejler invitationen (også ved annullering eller andre exceptions), slettes kontakten igen med `CancellationToken.None`, og den oprindelige fejl kastes videre. Lykkes sletningen ikke, logges en `Error` med kontaktens id.
- **Sletning:** kun et `contactId` fra medlemmets egen følgerliste slettes, så et forkert id aldrig rammer noget andet.
- **Persondata:** navne og e-mailadresser logges aldrig. Logs nævner kun medlemmets og kontaktens id.
- Andre Dexcom-fejl (fx `Unavailable` eller `ContactNameAlreadyExists` ved et samtidigt kald) kastes videre til `GlobalExceptionHandler`.

## Faldgruber
- **Fanger `DexcomException`:** `InvalidCredentials`, `AccountLocked`, `SessionExpired` og `Unavailable` bliver udfald, og andre Dexcom-fejl i `SyncAsync` udskyder medlemmet. Det er en bevidst afvigelse fra `services.md` regel 14 (se `api/.claude/CLAUDE.md`). Fejl, der ikke kommer fra Dexcom (fx databasen), kastes videre, og workeren springer så medlemmet over i 5 minutter.
- **Kontolås:** der logges aldrig ind igen lige efter et afvist login. Kaldene sker i en rækkefølge, så et optaget navn ikke koster et login, og en konto, der allerede er medlem, kun koster ét kald.
- **Navn og login er adskilt:** `UpdateAsync` rører aldrig login, og `UpdateLoginAsync` ændrer aldrig navnet (repositoriet får det nuværende navn med). Så kan alt uden credentials bruges uden adgangskode, og login gives kun med `UpdateLoginAsync` og `CreateAsync`.
- **Samme konto:** `UpdateLoginAsync` med et nyt brugernavn afvises, hvis brugernavnet hører til en anden Dexcom-konto (`DifferentDexcomAccount`), så værdierne altid hører til den konto, de blev hentet fra.
- **Kun det seneste døgn:** Dexcom Share giver højst 24 timer. Har et medlem ikke været hentet i mere end et døgn (fx API'et stoppet eller medlemmet passivt), er de ældre værdier tabt.
- **Ingen hemmeligheder i logs:** login og session logges aldrig, kun medlemmets og familiens id og udfaldet.
- **Tom liste:** 0 hentede værdier kan betyde, at deling er slået fra i Dexcom-appen, eller at kontoen ikke har mindst én følger.
