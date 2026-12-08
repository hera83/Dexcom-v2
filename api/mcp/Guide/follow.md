# Følgere

En følger er en person, der ser et medlems glukoseværdier og får alarmer i appen Dexcom Follow, fx en forælder eller bedsteforælder. Følgerne hører til medlemmets Dexcom-konto og er de samme som under **Del** i Dexcom-appen. API'et gemmer dem ikke: `follow_*` læser og ændrer dem direkte hos Dexcom med medlemmets gemte login.

## Felter

### Følger (`follow_get_followers`)
| Felt | Betydning |
|---|---|
| `contactId` | Følgerens id hos Dexcom. Bruges i `follow_delete`. |
| `contactName` | Følgerens navn i medlemmets følgerliste, fx Mormor. |
| `displayName` | Det navn, følgeren ser medlemmet under. |
| `isEnabled` | `true`, når følgeren får data. `false` for en invitation, der ikke er accepteret endnu, og for en følger, der er slået fra i Dexcom-appen. |
| `state` | Dexcoms tilstand som tal. Set indtil nu: 2 = invitation ikke accepteret, 6 = slået til, 7 = slået fra. |
| `inviteExpiresAtUtc` | Hvornår invitationen udløber (UTC), ca. 7 dage efter, den blev sendt. Har kun betydning, mens den ikke er accepteret. |

### Invitation (`follow_invite`)
| Felt | Betydning | Regler |
|---|---|---|
| `contactName` | Følgerens navn i følgerlisten. | Påkrævet, højst 200 tegn, unikt på medlemmets konto (store og små bogstaver tæller ikke). |
| `emailAddress` | Følgerens e-mailadresse. Dexcom sender invitationen hertil med det samme. | Påkrævet, en gyldig e-mailadresse. |
| `displayName` | Det navn, følgeren ser medlemmet under, og som står i e-mailen. | Valgfri, højst 200 tegn. Standard: medlemmets navn i familien. |
| `alerts` | Følgerens alarmer (se nedenfor). | Valgfri. Udeladte alarmer og felter får standardværdien. |

### Alarmer
Hver alarm (`high`, `low`, `urgentLow`, `noData`) har `isEnabled`, `threshold` (grænsen i mmol/L, 2.2-22.2), `delayMinutes` (hvor længe tilstanden skal vare, før alarmen lyder, 0-1440) og `repeatMinutes` (hvornår den gentages, 0-1440, 0 = gentages ikke).

| Alarm | Standard | Grænse |
|---|---|---|
| `high` (høj) | Fra, over 11.1, efter 60 minutter, gentages efter 120 minutter | Kan ændres. Skal være over grænsen for lav. |
| `low` (lav) | Fra, under 3.9, efter 30 minutter, gentages efter 120 minutter | Kan ændres. |
| `urgentLow` (akut lav) | Til, under 3.1, med det samme, gentages efter 30 minutter | Fast (3.1). Kan slås fra, men `threshold` må ikke sendes. |
| `noData` (ingen data) | Fra, efter 60 minutter uden data, gentages ikke | Ingen grænse: `threshold` må ikke sendes. `delayMinutes` er tiden uden data. |

Følgeren kan selv ændre alarmerne i Dexcom Follow bagefter.

## Regler
- **E-mailen sendes med det samme.** `follow_invite` kan ikke fortrydes, og hvert kald sender en ny invitation. Bekræft navn, e-mailadresse og alarmer med brugeren før kaldet.
- **Invitationen** skal accepteres i appen Dexcom Follow inden for ca. 7 dage. Indtil da står følgeren i listen med `isEnabled` `false` og `state` 2.
- **Sletning:** `follow_delete` virker kun på en kontakt fra medlemmets egen følgerliste. Følgeren mister data og alarmer med det samme og får ingen besked. Kan ikke fortrydes: følgeren skal inviteres igen og vælge sine alarmer igen. Bekræft med brugeren først.
- **Slå til og fra:** en følger kan ikke slås fra og til via MCP eller API'et. Det gøres i Dexcom-appen.
- **Passivt medlem:** `follow_*` giver 409, og API'et prøver ikke at logge ind (for at undgå at låse kontoen). En person skal først give medlemmet nyt login via API'et (`Family/UpdateLogin`).
- **Navne trimmes:** mellemrum før og efter fjernes, før navnet tjekkes og sendes.
- **Persondata:** følgernes navne og e-mailadresser er persondata. Vis dem kun for brugeren, der spørger.
- **Fejl hos Dexcom:** 502 eller 504 betyder, at Dexcom ikke kunne nås. Prøv igen senere. Fejler en invitation hos Dexcom, sletter API'et kontakten igen, så der ikke ligger en halv følger på kontoen.

## Arbejdsgange

### Se et medlems følgere
1. `family_get_all`: find medlemmets id.
2. `follow_get_followers` med `familyMemberId`.
3. Vis navn og om følgeren er aktiv (`isEnabled`), eller om invitationen venter.

### Invitér en følger
1. `family_get_all`: find medlemmets id, og tjek, at status er `Active`.
2. `follow_get_followers`: tjek, at `contactName` ikke er brugt.
3. Spørg om alarmer, og få brugerens bekræftelse af navn, e-mailadresse og alarmer.
4. `follow_invite` med `familyMemberId` og `request`.
5. Fortæl, at følgeren skal acceptere invitationen i Dexcom Follow inden for 7 dage.

Prompten `follow_invite_follower` gør det samme.

### Fjern en følger
1. `family_get_all`: find medlemmets id.
2. `follow_get_followers`: find følgerens `contactId`.
3. Få brugerens bekræftelse.
4. `follow_delete` med `familyMemberId` og `contactId`.
5. `follow_get_followers`: tjek, at følgeren er væk.

Prompten `follow_remove_follower` gør det samme.

## Eksempel
Kald `follow_invite` med:

```json
{
  "familyMemberId": "01a1c9d6-…",
  "request": {
    "contactName": "Mormor",
    "emailAddress": "mormor@example.com",
    "alerts": { "high": { "isEnabled": true, "threshold": 13.0 }, "low": { "isEnabled": true } }
  }
}
```

Svaret har `contactId`, `subscriptionId`, navnene og alle fire alarmer med de værdier, invitationen blev sendt med.
