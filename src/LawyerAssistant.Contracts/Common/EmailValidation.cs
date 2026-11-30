using System.Text.RegularExpressions;

namespace LawyerAssistant.Contracts.Common;

/// <summary>Client/server format validation; registration still needs identity verification.</summary>
public static partial class EmailValidation
{
    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9._%+\-]*@[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    public static bool IsValid(string? email) =>
        !string.IsNullOrWhiteSpace(email) && email.Length <= 254 &&
        !email.Contains("..", StringComparison.Ordinal) &&
        EmailPattern().IsMatch(email.Trim());
}
