using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Follow;

/// <summary>Én af følgerens alarmer. I et kald får udeladte felter standardværdien. I et svar er alle felter sat.</summary>
public class FollowAlertDto
{
    /// <summary>Om alarmen er slået til.</summary>
    public bool? IsEnabled { get; set; }

    /// <summary>
    /// Grænsen i mmol/L (2.2-22.2): høj-alarmen udløses over grænsen og lav-alarmen under. Kan ikke sættes for akut lav
    /// (fast 3.1) og ingen data. I et svar står akut lavs faste grænse, og ingen data har null.
    /// </summary>
    [Range(2.2, 22.2)]
    public decimal? Threshold { get; set; }

    /// <summary>Minutter, tilstanden skal vare, før alarmen udløses (0-1440). For ingen data er det minutter uden data.</summary>
    [Range(0, 1440)]
    public int? DelayMinutes { get; set; }

    /// <summary>Minutter, før alarmen gentages (0-1440).</summary>
    [Range(0, 1440)]
    public int? RepeatMinutes { get; set; }
}
