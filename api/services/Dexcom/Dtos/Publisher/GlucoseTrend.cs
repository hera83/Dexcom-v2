namespace api.Services.Dexcom.Dtos.Publisher;

/// <summary>Dexcoms trendpil. Tallene er Dexcoms egne fra det ældre talformat.</summary>
public enum GlucoseTrend
{
    /// <summary>Ukendt eller manglende trend. Servicens egen værdi, ikke Dexcoms.</summary>
    Unknown = -1,

    /// <summary>Ingen trend.</summary>
    None = 0,

    /// <summary>Stiger hurtigt (↑↑).</summary>
    DoubleUp = 1,

    /// <summary>Stiger (↑).</summary>
    SingleUp = 2,

    /// <summary>Stiger langsomt (↗).</summary>
    FortyFiveUp = 3,

    /// <summary>Stabil (→).</summary>
    Flat = 4,

    /// <summary>Falder langsomt (↘).</summary>
    FortyFiveDown = 5,

    /// <summary>Falder (↓).</summary>
    SingleDown = 6,

    /// <summary>Falder hurtigt (↓↓).</summary>
    DoubleDown = 7,

    /// <summary>Trenden kan ikke beregnes.</summary>
    NotComputable = 8,

    /// <summary>Trenden er ikke tilgængelig (ændringen er uden for måleområdet).</summary>
    RateOutOfRange = 9
}
