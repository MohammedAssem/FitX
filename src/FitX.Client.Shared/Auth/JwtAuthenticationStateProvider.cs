using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Blazored.LocalStorage;
using FitX.Client.Models;
using Microsoft.AspNetCore.Components.Authorization;

namespace FitX.Client.Auth;

public class JwtAuthenticationStateProvider : AuthenticationStateProvider
{
    private readonly TokenStore _store;
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

    /// <summary>
    /// Receive TokenStore via DI so each portal's per-portal
    /// <see cref="TokenStoreOptions"/> is honoured.
    /// </summary>
    public JwtAuthenticationStateProvider(TokenStore store)
    {
        _store = store;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await _store.GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(token)) return Anonymous;

        try
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            if (jwt.ValidTo <= DateTime.UtcNow) return Anonymous;

            var claims = jwt.Claims.ToList();
            var roleClaims = claims.Where(c => c.Type == "role" || c.Type == ClaimTypes.Role).ToList();
            var identity = new ClaimsIdentity(claims.Except(roleClaims), "jwt", JwtRegisteredClaimNames.Email, ClaimTypes.Role);
            foreach (var rc in roleClaims) identity.AddClaim(new Claim(ClaimTypes.Role, rc.Value));

            return new AuthenticationState(new ClaimsPrincipal(identity));
        }
        catch
        {
            return Anonymous;
        }
    }

    public async Task NotifyLoginAsync(AuthResponse response)
    {
        await _store.SaveAsync(response);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task NotifyLogoutAsync()
    {
        await _store.ClearAsync();
        NotifyAuthenticationStateChanged(Task.FromResult(Anonymous));
    }
}
