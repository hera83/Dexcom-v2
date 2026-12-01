using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Follow;

[Description("Én af følgerens alarmer. I et kald får udeladte felter standardværdien. I et svar er alle felter sat.")]
public class FollowAlertDto
{
    [Description("Om alarmen er slået til.")]
    public bool? IsEnabled { get; set; }

    [Description("Grænsen i mmol/L (2.2-22.2): høj-alarmen udløses over grænsen og lav-alarmen under. Kan ikke sættes for akut lav (fast 3.1) og ingen data. I et svar står akut lavs faste grænse, og ingen data har null.")]
    [Range(2.2, 22.2)]
    public decimal? Threshold { get; set; }

    [Description("Minutter, tilstanden skal vare, før alarmen udløses (0-1440). For ingen data er det minutter uden data.")]
    [Range(0, 1440)]
    public int? DelayMinutes { get; set; }

    [Description("Minutter, før alarmen gentages (0-1440). 0 betyder, at den ikke gentages.")]
    [Range(0, 1440)]
    public int? RepeatMinutes { get; set; }
}
