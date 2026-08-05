using System.Text.RegularExpressions;

namespace ResortManagementSystem.Services;

public sealed record GuestMetadataRecord(
    string GuestType,
    string AssistanceNotes,
    string ProfileImagePath,
    string Notes);

public static class GuestMetadata
{
    private static readonly Regex MetadataLine = new(
        @"^\[(?<key>GuestType|Assistance|Photo):(?<value>.*)\]\s*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase,
        TimeSpan.FromMilliseconds(250));

    public static GuestMetadataRecord Parse(string? storedNotes)
    {
        string guestType = "Standard";
        string assistance = string.Empty;
        string photo = string.Empty;
        List<string> noteLines = [];

        foreach (string line in (storedNotes ?? string.Empty).Replace("\r\n", "\n").Split('\n'))
        {
            Match match = MetadataLine.Match(line.Trim());
            if (!match.Success)
            {
                noteLines.Add(line);
                continue;
            }

            string key = match.Groups["key"].Value;
            string value = match.Groups["value"].Value.Trim();
            if (key.Equals("GuestType", StringComparison.OrdinalIgnoreCase))
            {
                guestType = string.IsNullOrWhiteSpace(value) ? "Standard" : value;
            }
            else if (key.Equals("Assistance", StringComparison.OrdinalIgnoreCase))
            {
                assistance = value;
            }
            else if (key.Equals("Photo", StringComparison.OrdinalIgnoreCase))
            {
                photo = value;
            }
        }

        return new GuestMetadataRecord(
            NormalizeGuestType(guestType, assistance),
            assistance,
            photo,
            string.Join(Environment.NewLine, noteLines).Trim());
    }

    public static string Compose(
        string? guestType,
        string? assistanceNotes,
        string? profileImagePath,
        string? notes)
    {
        string normalizedType = NormalizeGuestType(guestType, assistanceNotes);
        List<string> lines = [$"[GuestType:{normalizedType}]"];

        if (!string.IsNullOrWhiteSpace(assistanceNotes))
        {
            lines.Add($"[Assistance:{assistanceNotes.Trim()}]");
        }

        if (!string.IsNullOrWhiteSpace(profileImagePath))
        {
            lines.Add($"[Photo:{profileImagePath.Trim()}]");
        }

        if (!string.IsNullOrWhiteSpace(notes))
        {
            lines.Add(notes.Trim());
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string NormalizeGuestType(string? guestType, string? assistance)
    {
        if (!string.IsNullOrWhiteSpace(assistance))
        {
            return "Needs Assistance";
        }

        return guestType?.Trim().Equals("VIP", StringComparison.OrdinalIgnoreCase) == true
            ? "VIP"
            : "Standard";
    }
}
