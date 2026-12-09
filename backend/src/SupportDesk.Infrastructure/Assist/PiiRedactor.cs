using System.Text.RegularExpressions;

namespace SupportDesk.Infrastructure.Assist;

// Contact and credential data is never needed to triage or summarise a ticket, so it stays out of
// third-party requests. Order matters: card numbers must go before the broader phone pattern.
internal static partial class PiiRedactor
{
    public const string CustomerPlaceholder = "[customer]";

    public static string Redact(string text, string? customerName = null)
    {
        var result = EmailAddress().Replace(text, "[email]");
        result = CardNumber().Replace(result, "[card]");
        result = PhoneNumber().Replace(result, "[phone]");
        result = Secret().Replace(result, "[secret]");

        if (!string.IsNullOrWhiteSpace(customerName))
        {
            result = result.Replace(customerName.Trim(), CustomerPlaceholder, StringComparison.OrdinalIgnoreCase);
        }

        return result;
    }

    [GeneratedRegex(@"[\w.+-]+@[\w-]+(\.[\w-]+)+")]
    private static partial Regex EmailAddress();

    [GeneratedRegex(@"\b(?:\d[ -]?){13,19}\b")]
    private static partial Regex CardNumber();

    [GeneratedRegex(@"\+?\d[\d\s().-]{6,}\d")]
    private static partial Regex PhoneNumber();

    [GeneratedRegex(@"\b(?:(?:sk|pk|api|key|token|secret)[-_][A-Za-z0-9_-]{8,}|[A-Fa-f0-9]{32,}|[A-Za-z0-9_-]{40,})\b", RegexOptions.IgnoreCase)]
    private static partial Regex Secret();
}
