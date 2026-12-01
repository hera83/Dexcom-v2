namespace api.Extensions;

/// <summary>
/// Omregning mellem mg/dL (Dexcoms enhed, som værdierne gemmes i) og mmol/L (API'ets enhed).
/// mmol/L = mg/dL / 18 med én decimal, ligesom i Dexcom-servicens dokumentation.
/// </summary>
public static class GlucoseUnitHelper
{
    public const string Unit = "mmol/L";
    public const decimal MgdlPerMmol = 18m;

    /// <summary>Værdien i mmol/L med én decimal, som brugeren ser den. 70 mg/dL giver 3.9, og 180 giver 10.0.</summary>
    public static decimal ToMmol(int mgdl) => OneDecimal(mgdl / MgdlPerMmol);

    /// <summary>Værdien i mg/dL som nærmeste heltal, fx til en alarmgrænse. 3.9 giver 70, og 11.1 giver 200.</summary>
    public static int ToMgdl(decimal mmol) => (int)Math.Round(mmol * MgdlPerMmol, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Afrunder til én decimal og beholder decimalen, så 10 skrives som 10.0 i JSON (decimal husker antallet af decimaler).
    /// </summary>
    public static decimal OneDecimal(decimal value) => Math.Round(value, 1, MidpointRounding.AwayFromZero) + 0.0m;

    /// <summary>
    /// Den mindste mg/dL-værdi, der vises som mindst mmol (fx 3.9 → 70). Så sammenlignes grænserne med den afrundede
    /// mmol/L-værdi, brugeren ser, mens databasen sammenligner heltal.
    /// </summary>
    public static int LowestMgdlAtOrAbove(decimal mmol)
    {
        var mgdl = (int)Math.Floor(mmol * MgdlPerMmol) - 2;
        while (ToMmol(mgdl) < mmol)
        {
            mgdl++;
        }

        return mgdl;
    }

    /// <summary>Den største mg/dL-værdi, der vises som højst mmol (fx 10.0 → 180).</summary>
    public static int HighestMgdlAtOrBelow(decimal mmol)
    {
        var mgdl = (int)Math.Ceiling(mmol * MgdlPerMmol) + 2;
        while (ToMmol(mgdl) > mmol)
        {
            mgdl--;
        }

        return mgdl;
    }
}
