using Blazored.LocalStorage;
using FitX.Client.Models;

namespace FitX.Client.Auth;

/// <summary>
/// Per-portal localStorage key set. Each WASM portal registers its own
/// instance — FitX.Client keeps the original "fitx.*" keys for backward
/// compatibility with already-issued sessions; FitX.Admin uses
/// "fitx.admin.*" so an admin's token doesn't auto-grant the athlete
/// portal a session and vice versa.
/// </summary>
public class TokenStoreOptions
{
    public string AccessTokenKey { get; init; } = "fitx.access";
    public string RefreshTokenKey { get; init; } = "fitx.refresh";
    public string UserKey { get; init; } = "fitx.user";
}

public class TokenStore
{
    /// <summary>Default key used when no TokenStoreOptions is registered.
    /// Preserves the original FitX.Client behaviour for already-deployed sessions.</summary>
    public const string AccessTokenKey = "fitx.access";
    public const string RefreshTokenKey = "fitx.refresh";
    public const string UserKey = "fitx.user";

    private readonly ILocalStorageService _local;
    private readonly TokenStoreOptions _opts;

    public TokenStore(ILocalStorageService local, TokenStoreOptions? options = null)
    {
        _local = local;
        _opts = options ?? new TokenStoreOptions();
    }

    public ValueTask<string?> GetAccessTokenAsync()  => _local.GetItemAsStringAsync(_opts.AccessTokenKey);
    public ValueTask<string?> GetRefreshTokenAsync() => _local.GetItemAsStringAsync(_opts.RefreshTokenKey);
    public ValueTask<UserInfo?> GetUserAsync()       => _local.GetItemAsync<UserInfo>(_opts.UserKey);

    public async Task SaveAsync(AuthResponse response)
    {
        await _local.SetItemAsStringAsync(_opts.AccessTokenKey, response.AccessToken);
        await _local.SetItemAsStringAsync(_opts.RefreshTokenKey, response.RefreshToken);
        await _local.SetItemAsync(_opts.UserKey, response.User);
    }

    public async Task ClearAsync()
    {
        await _local.RemoveItemAsync(_opts.AccessTokenKey);
        await _local.RemoveItemAsync(_opts.RefreshTokenKey);
        await _local.RemoveItemAsync(_opts.UserKey);
    }
}
