using System.Globalization;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace FitX.Client.Localization;

public class CultureService
{
    public const string CultureKey = "fitx.culture";
    public static readonly string[] Supported = { "en", "ar" };

    private readonly ILocalStorageService _local;
    private readonly IJSRuntime _js;
    private readonly NavigationManager _nav;

    public CultureService(ILocalStorageService local, IJSRuntime js, NavigationManager nav)
    {
        _local = local;
        _js = js;
        _nav = nav;
    }

    public string Current => CultureInfo.CurrentUICulture.Name.Split('-')[0];
    public bool IsRtl => CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;

    /// <summary>Called once at app startup from Program.cs.</summary>
    public async Task InitAsync()
    {
        var saved = await _local.GetItemAsStringAsync(CultureKey);
        var culture = !string.IsNullOrWhiteSpace(saved) && Supported.Contains(saved) ? saved : "en";
        Apply(new CultureInfo(culture));
        await ApplyDocumentDirectionAsync();
    }

    /// <summary>Save culture and full-reload so all components pick up the new strings.</summary>
    public async Task SetCultureAsync(string culture)
    {
        if (!Supported.Contains(culture)) return;
        if (Current == culture) return;

        await _local.SetItemAsStringAsync(CultureKey, culture);
        // Force a full page reload — IStringLocalizer reads CurrentUICulture lazily,
        // and components don't re-render automatically when culture changes mid-session.
        _nav.NavigateTo(_nav.Uri, forceLoad: true);
    }

    private static void Apply(CultureInfo c)
    {
        CultureInfo.DefaultThreadCurrentCulture = c;
        CultureInfo.DefaultThreadCurrentUICulture = c;
        CultureInfo.CurrentCulture = c;
        CultureInfo.CurrentUICulture = c;
    }

    private async Task ApplyDocumentDirectionAsync()
    {
        try
        {
            await _js.InvokeVoidAsync("eval",
                $"document.documentElement.setAttribute('lang','{CultureInfo.CurrentUICulture.Name}');" +
                $"document.documentElement.setAttribute('dir','{(IsRtl ? "rtl" : "ltr")}');");
        }
        catch { /* JS not yet ready, ignore */ }
    }
}
