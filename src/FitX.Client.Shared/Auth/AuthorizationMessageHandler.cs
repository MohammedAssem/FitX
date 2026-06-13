using System.Net.Http.Headers;

namespace FitX.Client.Auth;

public class AuthorizationMessageHandler : DelegatingHandler
{
    private readonly TokenStore _store;

    /// <summary>
    /// Receive TokenStore via DI so per-portal keys are honoured (see
    /// <see cref="TokenStoreOptions"/>).
    /// </summary>
    public AuthorizationMessageHandler(TokenStore store)
    {
        _store = store;
        InnerHandler = new HttpClientHandler();
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _store.GetAccessTokenAsync();
        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await base.SendAsync(request, cancellationToken);
    }
}
