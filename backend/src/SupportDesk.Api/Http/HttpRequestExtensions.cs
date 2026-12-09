using SupportDesk.Application.Common;

namespace SupportDesk.Api.Http;

internal static class HttpRequestExtensions
{
    public const string ActorHeader = "X-Actor";

    public static string GetActor(this HttpRequest request) => ActorName.Resolve(request.Headers[ActorHeader]);
}
