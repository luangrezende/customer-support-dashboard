using System.Text.Json.Serialization;

namespace SupportDesk.Domain.Enums;

public enum TicketEventKind
{
    [JsonStringEnumMemberName("created")]
    Created = 0,

    [JsonStringEnumMemberName("updated")]
    Updated = 1,

    [JsonStringEnumMemberName("commented")]
    Commented = 2,

    [JsonStringEnumMemberName("deleted-comment")]
    DeletedComment = 3,
}
