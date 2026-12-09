namespace SupportDesk.Application.Common;

public static class ActorName
{
    public const string Default = "Support Manager";

    private const int MaxLength = 80;

    public static string Resolve(string? headerValue)
    {
        var name = headerValue?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return Default;
        }

        return name.Length <= MaxLength ? name : name[..MaxLength];
    }
}
