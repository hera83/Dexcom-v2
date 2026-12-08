using System.ComponentModel;
using api.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace api.Mcp.Prompts;

[McpServerPromptType]
public class FollowPrompts
{
    // Samme adgang som de tools, prompten bruger (family_* og follow_*).
    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerPrompt(Name = "follow_invite_follower", Title = "Invitér en følger")]
    [Description("""
        Trin for trin: invitér en ny følger til et medlems Dexcom-konto efter tjek af navnet og brugerens bekræftelse.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        """)]
    public static string InviteFollower(
        [Description("Medlemmets navn i familien, fx Emma.")] string memberName,
        [Description("Følgerens navn i følgerlisten, fx Mormor.")] string contactName,
        [Description("Følgerens e-mailadresse. Dexcom sender invitationen hertil.")] string emailAddress) => $"""
        Invitér {contactName} ({emailAddress}) som følger af {memberName}. Følg trinene:

        1. Kald `family_get_all`, og find medlemmet {memberName}. Passer ingen eller flere, så spørg brugeren. Er medlemmet `Passive`, så stop og forklar, at en person først skal give medlemmet nyt login via API'et.
        2. Kald `follow_get_followers` med medlemmets id. Findes navnet {contactName} allerede (store og små bogstaver tæller ikke), så spørg brugeren om et andet navn.
        3. Spørg brugeren, om følgeren skal have andre alarmer end Dexcoms standard (høj, lav, akut lav og ingen data, se `get_guide` med topic `follow`). Udelad `alerts` for standarden.
        4. Vis navn, e-mailadresse og alarmer, og få brugerens bekræftelse. Dexcom sender e-mailen med det samme, og den kan ikke kaldes tilbage.
        5. Kald `follow_invite` med medlemmets id som `familyMemberId` og `request` med `contactName`, `emailAddress` og evt. `alerts`.
        6. Fortæl brugeren, at følgeren skal acceptere invitationen i appen Dexcom Follow inden for 7 dage, og vis alarmerne fra svaret.
        """;

    // Samme adgang som de tools, prompten bruger (family_* og follow_*).
    [Authorize(Policy = AuthorizationPolicies.StandardKeyOnly)]
    [McpServerPrompt(Name = "follow_remove_follower", Title = "Fjern en følger")]
    [Description("""
        Trin for trin: fjern en følger eller træk en invitation tilbage på et medlems Dexcom-konto efter brugerens bekræftelse.
        Adgang: Kun udstedte nøgler (familiens nøgle), ikke master-nøglen.
        """)]
    public static string RemoveFollower(
        [Description("Medlemmets navn i familien, fx Emma.")] string memberName,
        [Description("Følgerens navn i følgerlisten, fx Mormor.")] string contactName) => $"""
        Fjern følgeren {contactName} fra {memberName}. Følg trinene:

        1. Kald `family_get_all`, og find medlemmet {memberName}. Passer ingen eller flere, så spørg brugeren.
        2. Kald `follow_get_followers` med medlemmets id, og find følgeren {contactName}. Passer ingen eller flere, så vis listen og spørg brugeren.
        3. Fortæl brugeren, at følgeren straks mister data og alarmer, ikke får besked og skal inviteres igen for at følge igen. Få brugerens bekræftelse.
        4. Kald `follow_delete` med medlemmets id som `familyMemberId` og følgerens `contactId`.
        5. Kald `follow_get_followers` igen, og bekræft over for brugeren, at følgeren er væk.
        """;
}
