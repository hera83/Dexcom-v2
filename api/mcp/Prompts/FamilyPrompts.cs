using System.ComponentModel;
using api.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace api.Mcp.Prompts;

[McpServerPromptType]
public class FamilyPrompts
{
    // Samme adgang som de tools, prompten bruger (family_* og follow_*).
    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerPrompt(Name = "family_status", Title = "Familiens status lige nu")]
    [Description("""
        Trin for trin: et overblik over hvert medlems seneste glukoseværdi og trend, og hvilke medlemmer der er passive.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        """)]
    public static string Status() => """
        Giv et kort overblik over familiens glukoseværdier lige nu. Følg trinene:

        1. Kald `family_get_all`. Notér hvert medlems `id`, `name`, `status` og `lastReadingAtUtc`.
        2. For hvert medlem med status `Active`: kald `family_get_values` med medlemmets id og `request` med `fromUtc` = nu minus 1 time (UTC). Den sidste værdi i `items` er den nyeste. Notér værdi, `trend` og tidspunkt.
        3. For hvert medlem med status `Passive`: notér `statusReason`, og at der ikke kommer nye værdier, før en person giver medlemmet nyt login via API'et. Bed aldrig om en adgangskode.
        4. Vis én linje pr. medlem: navn, nyeste værdi i mmol/L, trend i ord (fx stiger, stabil, falder) og hvor mange minutter siden målingen var, i dansk tid. Er den nyeste værdi mere end 15 minutter gammel, så skriv, at medlemmet er uden for rækkevidde, og vis den sidste værdi og hvornår den blev målt.
        5. Nævn værdier under 3.9 eller over 10.0 mmol/L, men giv ingen behandlingsråd.
        """;

    // Samme adgang som de tools, prompten bruger (family_* og follow_*).
    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerPrompt(Name = "family_report", Title = "Rapport for et medlem")]
    [Description("""
        Trin for trin: en rapport over et medlems glukoseværdier for en periode med Time in Range, gennemsnit, variation og estimeret HbA1c.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        """)]
    public static string Report(
        [Description("Medlemmets navn i familien, fx Emma.")] string memberName,
        [Description("Antal dage tilbage fra nu, 1-90. Standard 14.")] string? days = null)
    {
        var period = int.TryParse(days, out var value) && value is >= 1 and <= 90 ? value : 14;
        return $"""
            Lav en rapport over {memberName}s glukoseværdier for de seneste {period} dage. Følg trinene:

            1. Kald `family_get_all`, og find medlemmet med navnet {memberName}. Passer ingen eller flere, så spørg brugeren. Er medlemmet `Passive`, så sig, at der ikke kommer nye værdier.
            2. Kald `family_get_statistics` med medlemmets id og `request` med `fromUtc` = nu minus {period} dage og `toUtc` = nu (UTC). Brug standardgrænserne 3.9-10.0, medmindre brugeren har bedt om andre.
            3. Tjek `coveragePercent`. Er den under 70 %, så skriv, at tallene bygger på få målinger.
            4. Kald `family_get_values` med medlemmets id uden `request` (det seneste døgn) for at beskrive det nyeste forløb, fx nat og dag.
            5. Skriv rapporten på dansk: Time in Range, tid under og over, gennemsnit, variationskoefficient (under 36 % er stabilt) og estimeret HbA1c i mmol/mol og %. Vis tidspunkter i dansk tid.
            6. Afslut med, at det er data og ikke en lægefaglig vurdering, og at mål og behandling aftales med behandleren.
            """;
    }
}
