using System.Text.RegularExpressions;

namespace SupportDesk.Infrastructure.Assist;

// Contact details are never needed to triage or summarise a ticket, so they stay out of third-party requests.
internal static partial class PiiRedactor
{
    public static string Redact(string text) =>
        PhoneNumber().Replace(EmailAddress().Replace(text, "[email]"), "[phone]");

    [GeneratedRegex(@"[\w.+-]+@[\w-]+(\.[\w-]+)+")]
    private static partial Regex EmailAddress();

    [GeneratedRegex(@"\+?\d[\d\s().-]{6,}\d")]
    private static partial Regex PhoneNumber();
}
