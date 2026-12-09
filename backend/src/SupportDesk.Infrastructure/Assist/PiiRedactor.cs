using System.Text.RegularExpressions;

namespace SupportDesk.Infrastructure.Assist;

// Contact and credential data is never needed to triage or summarise a ticket, so it stays out of
// third-party requests. Redaction is best effort: it catches common formats, not every possible secret.
// Order matters: credentials go first so their values are not split by the number patterns, and card
// numbers go before the broader phone pattern.
internal static partial class PiiRedactor
{
    public const string CustomerPlaceholder = "[customer]";

    public static string Redact(string text, string? customerName = null)
    {
        var result = AuthorizationHeader().Replace(text, "${name}: [secret]");
        result = BearerToken().Replace(result, "Bearer [secret]");
        result = KeyValueSecret().Replace(result, "${key}[secret]");
        result = EmailAddress().Replace(result, "[email]");
        result = CardNumber().Replace(result, "[card]");
        result = PhoneNumber().Replace(result, "[phone]");
        result = LongToken().Replace(result, "[secret]");

        if (!string.IsNullOrWhiteSpace(customerName))
        {
            result = result.Replace(customerName.Trim(), CustomerPlaceholder, StringComparison.OrdinalIgnoreCase);
        }

        return result;
    }

    [GeneratedRegex(@"\b(?<name>Authorization)\s*:\s*[^\r\n]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AuthorizationHeader();

    [GeneratedRegex(@"\bBearer\s+[A-Za-z0-9._~+/=-]{8,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BearerToken();

    // password=..., pwd: ..., api_key="...", token=...; the value is a quoted string or a run without spaces.
    [GeneratedRegex(
        @"(?<key>\b(?:password|passwd|pwd|secret|client[_-]?secret|token|access[_-]?token|api[_-]?key|apikey)\s*[:=]\s*)(?:""[^""\r\n]*""|'[^'\r\n]*'|[^\s,;]+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex KeyValueSecret();

    [GeneratedRegex(@"[\w.+-]+@[\w-]+(\.[\w-]+)+")]
    private static partial Regex EmailAddress();

    [GeneratedRegex(@"\b(?:\d[ -]?){13,19}\b")]
    private static partial Regex CardNumber();

    [GeneratedRegex(@"\+?\d[\d\s().-]{6,}\d")]
    private static partial Regex PhoneNumber();

    [GeneratedRegex(@"\b(?:(?:sk|pk|api|key|token|secret)[-_][A-Za-z0-9_-]{8,}|[A-Fa-f0-9]{32,}|[A-Za-z0-9+/_-]{40,}={0,2})(?![A-Za-z0-9+/_-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LongToken();
}
