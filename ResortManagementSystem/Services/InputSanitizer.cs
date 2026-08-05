using System.Text.RegularExpressions;

namespace ResortManagementSystem.Services;

public static class InputSanitizer
{
    private static readonly Regex MultiSpace = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex PhoneCharacters = new(@"^[0-9+()\-\s]{7,30}$", RegexOptions.Compiled);

    public static string SingleLine(string? value, int maxLength)
    {
        string normalized = MultiSpace.Replace((value ?? string.Empty).Trim(), " ");
        return normalized.Length <= maxLength ? normalized : normalized[..maxLength];
    }

    public static string MultiLine(string? value, int maxLength)
    {
        string normalized = (value ?? string.Empty).Trim();
        return normalized.Length <= maxLength ? normalized : normalized[..maxLength];
    }

    public static string Email(string? value, int maxLength = 255)
        => SingleLine(value, maxLength).ToLowerInvariant();

    public static string Phone(string? value)
    {
        string normalized = SingleLine(value, 30);
        if (!PhoneCharacters.IsMatch(normalized))
        {
            throw new InvalidOperationException("Phone number may contain only digits, spaces, +, -, and parentheses.");
        }

        return normalized;
    }
}
