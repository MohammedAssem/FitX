using System.Net.Http.Json;
using System.Text.Json;
using FitX.Client.Auth;
using FitX.Client.Models;

namespace FitX.Client.Services;

public class AuthService
{
    private readonly HttpClient _http;
    private readonly JwtAuthenticationStateProvider _authState;
    private readonly TokenStore _store;

    /// <summary>
    /// TokenStore now arrives via DI so per-portal TokenStoreOptions
    /// (set on FitX.Admin) is honoured. Previously this class
    /// constructed its own TokenStore from ILocalStorageService directly,
    /// which silently ignored the portal's custom key set.
    /// </summary>
    public AuthService(HttpClient http, JwtAuthenticationStateProvider authState, TokenStore store)
    {
        _http = http;
        _authState = authState;
        _store = store;
    }

    public async Task<(bool ok, string? error)> LoginAsync(LoginRequest request)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/login", request);
            if (!response.IsSuccessStatusCode)
                return (false, await ExtractErrorAsync(response, "Login failed"));

            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth == null) return (false, "Server returned no token");
            await _authState.NotifyLoginAsync(auth);
            return (true, null);
        }
        catch (HttpRequestException ex) { return (false, "Network error: " + ex.Message); }
        catch (Exception ex)             { return (false, ex.Message); }
    }

    public async Task<(bool ok, string? error)> RegisterAsync(RegisterRequest request)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/register", request);
            if (!response.IsSuccessStatusCode)
                return (false, await ExtractErrorAsync(response, "Registration failed"));

            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth == null) return (false, "Server returned no token");
            await _authState.NotifyLoginAsync(auth);
            return (true, null);
        }
        catch (HttpRequestException ex) { return (false, "Network error: " + ex.Message); }
        catch (Exception ex)             { return (false, ex.Message); }
    }

    public async Task LogoutAsync()
    {
        var refresh = await _store.GetRefreshTokenAsync();
        if (!string.IsNullOrWhiteSpace(refresh))
        {
            try { await _http.PostAsJsonAsync("api/auth/logout", new { RefreshToken = refresh }); }
            catch { /* ignore */ }
        }
        await _authState.NotifyLogoutAsync();
    }

    public ValueTask<UserInfo?> GetCurrentUserAsync() => _store.GetUserAsync();

    public async Task<(bool ok, string? devToken, string? error)> RequestPasswordResetAsync(string emailOrPhone)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/forgot-password", new { EmailOrPhone = emailOrPhone });
            if (!response.IsSuccessStatusCode)
                return (false, null, await ExtractErrorAsync(response, "Could not request password reset"));

            var body = await response.Content.ReadFromJsonAsync<ForgotPasswordResponseModel>();
            return (true, body?.DevToken, null);
        }
        catch (HttpRequestException ex) { return (false, null, "Network error: " + ex.Message); }
        catch (Exception ex)             { return (false, null, ex.Message); }
    }

    public async Task<(bool ok, string? error)> ResetPasswordAsync(string token, string newPassword)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/reset-password", new { Token = token, NewPassword = newPassword });
            if (!response.IsSuccessStatusCode)
                return (false, await ExtractErrorAsync(response, "Could not reset password"));
            return (true, null);
        }
        catch (HttpRequestException ex) { return (false, "Network error: " + ex.Message); }
        catch (Exception ex)             { return (false, ex.Message); }
    }

    private static async Task<string> ExtractErrorAsync(HttpResponseMessage response, string fallback)
    {
        var raw = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(raw))
            return $"{fallback} (HTTP {(int)response.StatusCode})";

        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("error", out var errorProp) && errorProp.ValueKind == JsonValueKind.String)
                    return errorProp.GetString() ?? fallback;

                if (doc.RootElement.TryGetProperty("title", out var titleProp) && titleProp.ValueKind == JsonValueKind.String)
                    return titleProp.GetString() ?? fallback;

                if (doc.RootElement.TryGetProperty("detail", out var detailProp) && detailProp.ValueKind == JsonValueKind.String)
                    return detailProp.GetString() ?? fallback;
            }
        }
        catch { /* not JSON, fall through */ }

        return raw.Length > 300 ? raw[..300] : raw;
    }
}
