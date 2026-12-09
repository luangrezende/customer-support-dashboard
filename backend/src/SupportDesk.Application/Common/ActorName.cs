namespace SupportDesk.Application.Common;

public static class ActorName
{
    public const string Default = "Support Manager";

    // A missing or blank name is the default actor. Anything else must be the default actor or a team member
    // (compared ignoring case) and is returned under its canonical spelling, so history never records free text.
    public static Result<string> Resolve(string? headerValue, IEnumerable<string> teamMembers)
    {
        var name = headerValue?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return Default;
        }

        var known = teamMembers.Prepend(Default).FirstOrDefault(member => string.Equals(member, name, StringComparison.OrdinalIgnoreCase));

        return known is null ? Error.UnknownActor() : known;
    }
}
