using System.Text.Json.Serialization;

namespace SupportDesk.Domain.Enums;

public enum SlaState
{
    [JsonStringEnumMemberName("onTrack")]
    OnTrack = 0,

    [JsonStringEnumMemberName("atRisk")]
    AtRisk = 1,

    [JsonStringEnumMemberName("breached")]
    Breached = 2,

    [JsonStringEnumMemberName("met")]
    Met = 3,
}
