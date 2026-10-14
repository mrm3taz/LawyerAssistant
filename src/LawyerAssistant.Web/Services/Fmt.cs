namespace LawyerAssistant.Web.Services;

public static class Fmt
{
    public static string Date(DateTime utc) => utc.ToLocalTime().ToString("yyyy-MM-dd");
    public static string When(DateTime utc) => utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

    public static string Size(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        double size = bytes;
        var i = 0;
        while (size >= 1024 && i < units.Length - 1)
        {
            size /= 1024;
            i++;
        }
        return $"{size:0.#} {units[i]}";
    }

    /// <summary>First letters of the first and last name, for the avatar.</summary>
    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";

        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var first = parts[0][0];
        return parts.Length > 1
            ? $"{first}{parts[^1][0]}".ToUpperInvariant()
            : first.ToString().ToUpperInvariant();
    }
}
