using System.Text.Json.Serialization;

namespace SupportDesk.Application.Assist;

public enum AssistSource
{
    [JsonStringEnumMemberName("model")]
    Model = 0,

    [JsonStringEnumMemberName("rules")]
    Rules = 1,
}
