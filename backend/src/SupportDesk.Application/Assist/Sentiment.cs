using System.Text.Json.Serialization;

namespace SupportDesk.Application.Assist;

public enum Sentiment
{
    [JsonStringEnumMemberName("calm")]
    Calm = 0,

    [JsonStringEnumMemberName("concerned")]
    Concerned = 1,

    [JsonStringEnumMemberName("frustrated")]
    Frustrated = 2,
}
