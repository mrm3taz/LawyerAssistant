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
}
