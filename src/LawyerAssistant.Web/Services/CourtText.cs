using LawyerAssistant.Contracts.Courts;

namespace LawyerAssistant.Web.Services;

/// <summary>Shows court names in the current language.</summary>
public static class CourtText
{
    public static string Type(string? code, bool arabic) =>
        CourtCatalog.Types.FirstOrDefault(t => t.Code == code) is { } t ? (arabic ? t.Ar : t.En) : "";

    public static string Governorate(string? code, bool arabic) =>
        CourtCatalog.Governorates.FirstOrDefault(g => g.Code == code) is { } g ? (arabic ? g.Ar : g.En) : "";

    /// <summary>The catalog name when the case has a court code, otherwise the older free-text court.</summary>
    public static string Court(string? code, string? legacyText, bool arabic) =>
        CourtCatalog.FindCourt(code) is { } c ? (arabic ? c.Ar : c.En) : legacyText ?? "";
}
