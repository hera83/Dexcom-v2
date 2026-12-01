# Dexcom (service)

**Formål:** Klient til Dexcom Share (uofficielt API) for en Dexcom-bruger i Danmark: login i to trin, de seneste glukoseværdier, følgerlisten, serverens tid og invitation og sletning af følgere.
**Brug det når:** opgaven skal logge ind hos Dexcom Share, hente glukoseværdier, følgere eller status derfra, eller invitere eller fjerne en følger.
**Brug det ikke til:** at gemme login, sessioner eller værdier. Det gør kalderen via et repository, og sessionshåndtering (cache, nyt login) hører til en manager (se `managers.md`).
**Bruges af:** `FamilyMemberManager` (`managers/FamilyMembers/`), der gemmer medlemmernes login og session krypteret, henter glukoseværdier til `app.db` og ser, inviterer og sletter følgere for `FollowController` (step 15).
**Eksternt system og konfiguration:** Dexcom Share, sektion `Dexcom` med `BaseUrl` (serveren, skal være https) og `ApplicationId` (Dexcom Share-appens application ID, en GUID). `appsettings.json` har de rigtige værdier: `https://shareous1.dexcom.com/ShareWebServices/Services/`, serveren uden for USA, som Danmark bruger, og det offentligt kendte application ID. Ingen af dem er secrets, og de kan overskrives med `Dexcom__BaseUrl` og `Dexcom__ApplicationId` (fx fra en `.env`-fil). Timeout (30 sekunder) og User-Agent er konstanter i `DexcomHttpClientFactory`. Brugerens login og session står aldrig i konfigurationen, men følger med hvert kald, så servicen kan bruges af flere brugere. Mønster: full (`DexcomSettings`, `DexcomConfigurationProvider`, `DexcomHttpClientFactory`). Dexcom har ingen OpenAPI-spec for Share, så `Documents/openapi.json` er lavet ud fra servicen (se openapi.json nedenfor).

## Metoder
| Gruppe (`Dtos/<Gruppe>/`) | Metode | Endpoint | Beskrivelse |
|---|---|---|---|
| General | `GetSystemUtcTimeAsync()` | `GET General/SystemUtcTime` | Dexcom-serverens ur (`UtcTime` og `OffsetMinutes`). Kræver ingen session. |
| General | `AuthenticatePublisherAccountAsync(AuthenticatePublisherAccountRequestDto request)` | `POST General/AuthenticatePublisherAccount` | Login trin 1. `AccountName` er brugernavnet, e-mailadressen eller telefonnummeret med + og landekode. Giver konto-id'et (`Guid`). |
| General | `LoginPublisherAccountByIdAsync(LoginPublisherAccountByIdRequestDto request)` | `POST General/LoginPublisherAccountById` | Login trin 2. Giver session-id'et (`Guid`), som gælder i højst ca. 24 timer. Konto-id'et kan også tages fra URL'en på Dexcoms kontoside, så trin 1 springes over. |
| Publisher | `ReadPublisherLatestGlucoseValuesAsync(Guid sessionId, ReadPublisherLatestGlucoseValuesRequestDto request)` | `POST Publisher/ReadPublisherLatestGlucoseValues?sessionId=…&minutes=…&maxCount=…` | De seneste værdier, nyeste først. `Minutes` 1-1440 (standard 10) og `MaxCount` 1-288 (standard 1). En tom liste er et normalt svar. |
| Publisher | `IsRemoteMonitoringSessionActiveAsync(Guid sessionId)` | `POST Publisher/IsRemoteMonitoringSessionActive?sessionId=…` | `true`, når kontoen har en aktiv fjernovervågning, dvs. at Dexcom-appen eller en modtager deler data. |
| Publisher | `ListPublisherAccountSubscriptionsAsync(Guid sessionId)` | `POST Publisher/ListPublisherAccountSubscriptions?sessionId=…` | Kontoens følgere og invitationer (`ListPublisherAccountSubscriptionsResponseDto`). Indeholder persondata. |
| Publisher | `DoesContactExistByNameAsync(Guid sessionId, DoesContactExistByNameRequestDto request)` | `POST Publisher/DoesContactExistByName?sessionId=…&contactName=…` | `true`, hvis kontoen har en kontakt med navnet (`ContactName` i følgerlisten). Finder også kontakter uden invitation. |
| Publisher | `CreateContactAsync(Guid sessionId, CreateContactRequestDto request)` | `POST Publisher/CreateContact?sessionId=…&contactName=…&emailAddress=…` | Opretter en kontakt (kommende følger) og giver kontakt-id'et (`Guid`). Sender ingen mail. Navnet skal være unikt på kontoen. |
| Publisher | `CreateSubscriptionInvitationAsync(Guid sessionId, Guid contactId, CreateSubscriptionInvitationRequestDto request)` | `POST Publisher/CreateSubscriptionInvitation?sessionId=…&contactId=…` med body | Inviterer kontakten som følger. Dexcom sender straks en mail med invitationen. Giver subscription-id'et (`SubscriptionId` i følgerlisten). |
| Publisher | `DeleteContactAsync(Guid sessionId, Guid contactId)` | `POST Publisher/DeleteContact?sessionId=…&contactId=…` | Sletter kontakten og dermed følgeren eller invitationen med det samme. `false`, hvis kontakten allerede er slettet. |

Ugyldigt input giver 400, før Dexcom kaldes, så det aldrig tæller mod kontolåsen. Det gælder et tomt brugernavn, en tom adgangskode, et tomt kontaktnavn eller visningsnavn, en ugyldig e-mailadresse, en nul-GUID, `Minutes` eller `MaxCount` uden for grænserne og alarmer uden for grænserne (se Følgere).

## Svaret fra ReadPublisherLatestGlucoseValues
Afprøvet mod Dexcom 2026-11-11 (step 07):
- `WT`, `ST` og `DT` kommer som `Date(<ms>)`, og `DT` har enhedens tidszone med (`Date(<ms>+0100)`). Det ældre `/Date(…)/` læses også. `WallTime` (WT) og `SystemTime` (ST) er i UTC, og `DisplayTime` (DT) har tidszonen som offset. Alle tre var det samme tidspunkt. Brug `WallTime` som målingens tidspunkt.
- `Value` er et heltal i mg/dL (mmol/L = mg/dL / 18). Både tal og tekst læses.
- `Trend` kommer som navn (`Flat`, `SingleUp`, `FortyFiveDown` …). Tallene 0-9 fra det ældre format læses også, og en ukendt værdi bliver `GlucoseTrend.Unknown`.
- Én værdi pr. 5 minutter: `minutes=1440, maxCount=288` gav 288 værdier over 23,9 timer.
- **Share har kun det seneste døgn.** Afprøvet 2026-11-11 direkte mod Dexcom uden om servicens grænser: `minutes` 2880, 4320, 10080 og 129600 (90 dage) og `maxCount` op til 25920 gav alle de samme 288 værdier over 23,9 timer, uden fejl. Dexcom ignorerer altså større værdier, så ældre data kan ikke hentes via Share. Længere historik kræver Dexcoms officielle API (OAuth, `api.dexcom.eu`, højst 30 dage pr. kald og 3 timers forsinkelse uden for USA) eller en CSV-eksport fra Dexcom Clarity.
- Mangler `WT`, `ST`, `DT` eller `Value` i et element, afvises hele svaret med 502, så et ændret format aldrig giver en forkert værdi.

## Svar fra de øvrige endpoints
Afprøvet mod Dexcom 2026-11-11 (step 08 og 09):
- **`SystemUtcTime`:** `{ "DateTime": "/Date(<ms>)/", "OffsetMinutes": 0 }`. Serverens ur afveg 0,2 sekunder fra det lokale ur.
- **`IsRemoteMonitoringSessionActive`** og **`DoesContactExistByName`:** `true` eller `false` som ren tekst. Servicen læser også `"true"` som JSON-streng.
- **`ListPublisherAccountSubscriptions`:** en liste med `ContactId`, `ContactName`, `DisplayName`, `IsEnabled`, `IsMonitoringSessionActive`, `Permissions`, `State`, `SubscriberId`, `SubscriptionId`, `InvitationId`, `DateTimeCreated`, `DateTimeModified` og `InviteExpires`. Detaljerne:
  - Id'erne er GUID'er. `SubscriberId` er nul-GUID'en for en invitation, der ikke er accepteret, men var det også for én aktiv følger. `InvitationId` var nul-GUID'en for alle følgere og for en ny invitation.
  - Datoerne kommer som `{ "DateTime": "/Date(<ms>)/", "OffsetMinutes": 0 }` og bliver `DateTimeOffset?` med `OffsetMinutes` som offset.
  - `Permissions` var 1 (kan se grafen) for alle følgere i testen.
  - `State` var 2 for en ny invitation (`IsEnabled = false`), 6 sammen med `IsEnabled = true` og 7 sammen med `IsEnabled = false`. Betydningen af tallene kendes ikke sikkert, så de er gemt som tal.
  - `InviteExpires` er ca. 7 dage efter oprettelsen (6 dage og 20 timer i svaret, også for de ældre følgere).
  - En kontakt uden invitation er ikke med i listen.

## Følgere: opret, invitér og slet
Afprøvet mod Dexcom 2026-11-11 (step 09) med en testkontakt og en testpostkasse. Kontakten blev slettet igen, og de eksisterende følgere var uændrede.

Flowet er `DoesContactExistByNameAsync` → `CreateContactAsync` → `CreateSubscriptionInvitationAsync`, og følgeren accepterer bagefter invitationen i Dexcom Follow-appen. `DeleteContactAsync` fjerner følgeren igen.

- **Kontaktnavne** er unikke pr. konto. Et navn, der findes, giver `ContactNameAlreadyExists` (409). Dexcom skelner ikke mellem store og små bogstaver, men mellemrum før og efter tæller med: `Anne` finder ikke en kontakt, der hedder `Anne ` med mellemrum. Servicen sender derfor kontaktnavne og visningsnavne præcis, som de er givet, og trimmer kun e-mailadressen.
- **`CreateContact`** svarer kontakt-id'et som JSON-streng. Kontakten er ikke med i følgerlisten, før den er inviteret, men `DoesContactExistByName` finder den. Invitér derfor altid lige efter oprettelsen, eller slet kontakten igen, så der ikke ligger en kontakt, som ikke kan ses i listen.
- **`CreateSubscriptionInvitation`** tager body'en i PascalCase og i samme rækkefølge som Dexcoms egen app: `{ "AlertSettings": { "HighAlert", "LowAlert", "FixedLowAlert", "NoDataAlert" }, "Permissions": 1, "DisplayName": "…" }`. Hver alarm har `MinValue`, `AlarmDelay`, `AlertType`, `IsEnabled`, `RealarmDelay`, `Sound` og `MaxValue`, og varighederne er ISO 8601 (`PT30M`, `PT1H`, `PT0M`, skrevet af `DexcomDurationJsonConverter`). Svaret er subscription-id'et som JSON-streng.
- Efter invitationen står kontakten i følgerlisten med `State` 2, `IsEnabled = false` og `InviteExpires` om ca. 7 dage. `SubscriptionId` er id'et fra `CreateSubscriptionInvitation`.
- **Mailen** kom frem i modtagerens indbakke 1-2 sekunder efter invitationen. Afsenderen er `noreply@mg.share2-dexcom.com`, og emnet er "<DisplayName> tilføjede dig på Dexcom SHARE". Mailen er på kontoens sprog (her dansk) og har knapper til at hente Dexcom Follow og til at acceptere invitationen i appen. Den siger, at invitationen udløber om 7 dage. Sletningen sendte ingen mail.
- **`DeleteContact`** svarer 200 uden body. Kontakten forsvinder med det samme fra følgerlisten, og navnet er ledigt igen. En kontakt, der allerede er slettet, giver `ContactAlreadyDeleted`, og så giver `DeleteContactAsync` `false`. Et kontakt-id, der aldrig har fandtes, er ikke afprøvet og giver indtil videre 502.

Standardalarmerne i `AlertSettingsDto` er dem, Dexcoms egen app sendte ifølge gisten. Følgeren kan selv ændre dem i Dexcom Follow.

| Alarm | `AlertType` | `MinValue`-`MaxValue` (mg/dL) | `AlarmDelay` | `RealarmDelay` | `Sound` | `IsEnabled` |
|---|---|---|---|---|---|---|
| `HighAlert` (høj) | 1 | 200-401 (over 200) | 1 time | 2 timer | `High.wav` | nej |
| `LowAlert` (lav) | 2 | 39-70 (under 70) | 30 minutter | 2 timer | `Low.wav` | nej |
| `FixedLowAlert` (akut lav) | 3 | 39-55 (under 55) | 0 | 30 minutter | `UrgentLow.wav` | ja |
| `NoDataAlert` (ingen data) | 4 | 39-401 | 1 time | 0 | `NoData.wav` | nej |

Før kaldet tjekkes, at `AlertType` passer til alarmen, at grænserne er 39-401 med `MinValue` højst `MaxValue`, at forsinkelserne er 0-24 timer, og at `Sound` ikke er tom. Ret derfor felterne i standardalarmerne i stedet for at lave nye `AlertDto`'er.

## Fejl
Alle fejl kastes som `DexcomException` med `StatusCode` (appens svar), `ErrorKind` (`DexcomErrorKind`), `UpstreamStatusCode` (Dexcoms status) og `DexcomCode` (Dexcoms `Code`). Fang den aldrig lokalt: `GlobalExceptionHandler` laver den om til ProblemDetails med beskeden som `detail`. Oversættelsen sker i `SendAsync`, `EnsureSuccessAsync`/`TranslateError`, `ReadIdentifier` og `Deserialize`. Forventede udfald, som `DeleteContactAsync` giver `false` for, går gennem `PostExpectingErrorAsync` og kastes ikke.

Dexcom svarer HTTP 500 med `{ "Code", "Message", "SubCode", "TypeName" }` på alle fejl. `SubCode` er en JSON-tekst med Dexcoms `OnlineException` (bl.a. `TypeString` som `ObjectAlreadyExists` og `InvalidState`). Servicen bruger kun `Code` og `Message`. Oversættelsen afviger bevidst fra `services.md` regel 15: login og session er kalderens input og ikke servicens egen konfiguration, så de giver 400 og ikke 502. En låst konto giver 429, og ukendte koder giver 502 i stedet for at blive sendt videre som 500.

| Situation | Dexcom svarer | Appen svarer | `ErrorKind` |
|---|---|---|---|
| `Dexcom:BaseUrl` er tom eller ikke en https-adresse, eller `Dexcom:ApplicationId` er tom, ikke en GUID eller nul-GUID'en (tjekkes før kaldet) | – | 500 med nøglens navn | `Configuration` |
| Ugyldigt input (tjekkes før kaldet) | – | 400 | `InvalidArgument` |
| Forkert brugernavn eller adgangskode | 500 med `SSO_AuthenticatePasswordInvalid`, `SSO_AuthenticateAccountNotFound`, `AccountPasswordInvalid` eller `SSO_InternalError` ("Cannot Authenticate …"), nul-GUID med 200, eller 401 på et login | 400 | `InvalidCredentials` |
| Kontoen er låst efter for mange forsøg | 500 med `SSO_AuthenticateMaxAttemptsExceeded` (også stavet `…Exceeed`) | 429 | `AccountLocked` |
| Sessionen er udløbet eller ukendt | 500 med `SessionNotValid` eller `SessionIdNotFound`, eller 401 uden kode | 400 | `SessionExpired` |
| Dexcom afviser et argument | 500 med `InvalidArgument` | 400 | `InvalidArgument` |
| Kontaktnavnet findes allerede | 500 med `ContactNameAlreadyExists` | 409 | `ContactNameAlreadyExists` |
| Kontakten er allerede slettet | 500 med `ContactAlreadyDeleted` | `DeleteContactAsync` giver `false`. Andre metoder giver 404. | `ContactNotFound` |
| Anden Dexcom-kode | 500 med ukendt `Code` | 502 med koden og Dexcoms tekst (maskeret) | `Unknown` |
| Dexcom kan ikke nås, eller TLS fejler | `HttpRequestException` | 502 | `Unavailable` |
| Timeout (30 sekunder, fast i koden) | – | 504 | `Unavailable` |
| Rate limiting | 429 | 429 | `Unavailable` |
| Andre statuskoder uden Dexcom-kode (fx 403 eller 404 fra Cloudflare) | 4xx/5xx | 502 | `Unknown` |
| Svaret kan ikke læses (fx HTML, et ændret format eller nul-GUID'en som nyt id) | 200 eller 500 | 502 | `InvalidResponse` |

Kalderens egen annullering (`CancellationToken`) sendes videre som `OperationCanceledException` og oversættes ikke.

## Faldgruber
- **Kontolås:** flere forkerte logins i træk låser brugerens Dexcom-konto i ca. 10-15 minutter. Servicen prøver aldrig et kald igen. Log ikke ind igen ved `InvalidCredentials` eller `AccountLocked`, og log kun ind igen én gang ved `SessionExpired`.
- **Tilstandsløs:** servicen gemmer ingen sessioner. Genbrug session-id'et, indtil Dexcom svarer `SessionExpired` (efter højst ca. 24 timer, tidligere ved inaktivitet), i stedet for at logge ind før hvert kald.
- **Sletning stopper alarmer:** `DeleteContactAsync` fjerner følgeren med det samme, og følgeren får hverken data eller alarmer mere. Slet kun den kontakt, brugeren har valgt, og brug `ContactId` fra følgerlisten, aldrig et navn alene.
- **Invitationen sender en mail** med det samme og kan ikke kaldes tilbage. Slet kontakten for at trække invitationen tilbage.
- **Ingen hemmeligheder i fejl og logs:** fejlbeskeder nævner kun endpointets sti. Adgangskode, brugernavn, konto-id, session-id, kontaktnavne, e-mailadresser og visningsnavne kommer aldrig med, og i Dexcoms egen fejltekst maskeres id'er, e-mailadresser og telefonnumre. `HttpClient`-loggen viser URL'en med `?*` i stedet for query-strengen, så session-id'et, kontaktnavnet og e-mailadressen ikke kommer i `log.db` (afprøvet i step 07, 08 og 09).
- **Persondata:** følgerlisten indeholder følgernes navne og brugerens visningsnavn, som kan være brugerens Dexcom-brugernavn. Kontakter har desuden en e-mailadresse. Log det ikke, og gem det kun, hvis opgaven kræver det.
- **Tom liste:** kommer, når der ikke er data i perioden, når deling er slået fra i Dexcom-appen, eller når brugeren ikke har mindst én følger.
- **Kun serveren uden for USA er afprøvet:** med standardværdierne kan en konto fra USA eller Japan ikke logge ind. `Dexcom:BaseUrl` og `Dexcom:ApplicationId` kan pege på en anden Dexcom-server, men det er ikke afprøvet.
- **Konfigurationen tjekkes før kaldet:** et forkert `Dexcom:ApplicationId` når aldrig Dexcom, så det ikke kan tælle mod brugerens kontolås.
- **`LoginPublisherAccountByName`** er udeladt, fordi den er upålidelig (nul-session for brugernavne med specialtegn og ifølge en rapport fra 2025 slet ingen session). Brug de to login-trin.
- **Uofficielt API:** det kan ændres eller lukkes uden varsel. I 2021 kom `Value` fx som tekst en periode, og i november-december 2023 var svarene tomme i ca. to måneder. Data kan være forsinket eller mangle, og servicen kan ikke erstatte Dexcom-appens egne alarmer.
- **LOW og HIGH** (under 40 og over 400 mg/dL) er ikke set i et svar endnu. Kommer de som tekst i stedet for tal, afvises svaret med 502.
- Ifølge én rapport fra 2023 bruger Dexcom kun de første 20 tegn af en adgangskode. Servicen ændrer ikke adgangskoden.

## openapi.json
`Documents/openapi.json` beskriver de samme 10 kald som tabellen Metoder i OpenAPI 3.0.3 med Dexcoms egne navne og formater, så Dexcom kan kaldes direkte fra fx Postman. Felterne i requests er Postman-variabler (`{{sessionId}}` osv.), svarene er opdigtede eksempler, og vejledningen til importen står øverst i filen. Filen indeholder ingen secrets eller persondata, og `applicationId` er også en variabel.

- Opdatér filen i samme ændring, som et kald tilføjes, fjernes eller ændres, og når en test viser noget nyt om et kald.
- Afprøvet 2026-11-12 med et midlertidigt testprogram, der kaldte alle 10 metoder i servicen mod en falsk Dexcom: stier, query-parametre (også rækkefølgen), headers og bodies i filen er dem, servicen sender, og servicen læser eksempel-svarene og oversætter fejlkoderne, som filen siger. Filen validerer med swagger-parser og med Postmans konverter (`openapi-to-postmanv2` 6.4.3).
- Postman skal importere med **Parameter generation** = **Example** (ellers bliver felterne `<uuid>` osv.) og **Folder organization** = **Tags** (ellers kommer hvert kald i sin egen mappe). Postman tager kun det første eksempel pr. statuskode med, viser id-svarene uden anførselstegn og dropper et eksempel-svar, der er `false`. Filen selv har dem alle.

## Kilder
[pydexcom](https://github.com/gagebenne/pydexcom), [gisten med Share-endpoints og kommentarer 2015-2025](https://gist.github.com/StephenBlackWasAlreadyTaken/adb0525344bedade1e25), [xDrip+](https://github.com/NightscoutFoundation/xDrip), [xDrip4iOS](https://github.com/JohanDegraeve/xdripswift) og [share2nightscout-bridge](https://github.com/nightscout/share2nightscout-bridge).
