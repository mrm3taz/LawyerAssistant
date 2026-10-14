using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.JSInterop;

namespace LawyerAssistant.Web.Services;

/// <summary>English / Arabic text and layout direction. Usage in pages: @L["Key"]</summary>
public class Localizer(ProtectedLocalStorage storage, IJSRuntime js)
{
    private const string Key = "la.lang";

    public string Culture { get; private set; } = "en";
    public bool IsRtl => Culture == "ar";

    /// <summary>Newer texts (TranslationsExtra) win over the original list.</summary>
    public string this[string key] =>
        TranslationsExtra.TryGet(key, Culture) ?? Translations.Get(key, Culture);

    public async Task InitializeAsync()
    {
        try
        {
            var result = await storage.GetAsync<string>(Key);
            if (result is { Success: true, Value: "ar" or "en" })
                Culture = result.Value!;
        }
        catch
        {
            // unreadable value: keep English
        }

        await ApplyDirectionAsync();
    }

    public async Task SetLanguageAsync(string culture)
    {
        Culture = culture == "ar" ? "ar" : "en";

        try { await storage.SetAsync(Key, Culture); } catch { /* ignore */ }

        await ApplyDirectionAsync();
    }

    private async Task ApplyDirectionAsync()
    {
        try
        {
            await js.InvokeVoidAsync("laSetDir", IsRtl ? "rtl" : "ltr", Culture);
        }
        catch
        {
            // JS not ready: harmless, MudRTLProvider still handles the layout
        }
    }
}
