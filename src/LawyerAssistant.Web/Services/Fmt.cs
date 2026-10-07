namespace LawyerAssistant.Web.Services;

public static class Fmt
{
    public static string Date(DateTime utc) => utc.ToLocalTime().ToString("yyyy-MM-dd");
    public static string When(DateTime utc) => utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
}
