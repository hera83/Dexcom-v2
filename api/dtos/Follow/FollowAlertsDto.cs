using System.ComponentModel;

namespace api.Dtos.Follow;

[Description("Følgerens fire alarmer. Standarden er den, Dexcoms egen app sender: høj over 11.1 (fra), lav under 3.9 (fra), akut lav under 3.1 (til) og ingen data i 60 minutter (fra). Følgeren kan selv ændre dem i Dexcom Follow bagefter.")]
public class FollowAlertsDto
{
    [Description("Høj. Standard: fra, over 11.1, efter 60 minutter, gentages efter 120 minutter.")]
    public FollowAlertDto? High { get; set; }

    [Description("Lav. Standard: fra, under 3.9, efter 30 minutter, gentages efter 120 minutter.")]
    public FollowAlertDto? Low { get; set; }

    [Description("Akut lav med den faste grænse 3.1. Standard: til, med det samme, gentages efter 30 minutter.")]
    public FollowAlertDto? UrgentLow { get; set; }

    [Description("Ingen data. Standard: fra, efter 60 minutter uden data, gentages ikke (0).")]
    public FollowAlertDto? NoData { get; set; }
}
