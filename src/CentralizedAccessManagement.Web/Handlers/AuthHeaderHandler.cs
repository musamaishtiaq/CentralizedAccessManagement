using CentralizedAccessManagement.Web.Services;
using System.Net.Http.Headers;

namespace CentralizedAccessManagement.Web.Handlers;

public sealed class AuthHeaderHandler : DelegatingHandler
{
    private readonly ITokenProvider _tokenProvider;

    public AuthHeaderHandler(ITokenProvider tokenProvider)
    {
        _tokenProvider = tokenProvider ?? throw new ArgumentNullException(nameof(tokenProvider));
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var excludedPaths = new[]
        {
            "/api/v1/token/login",
            "/api/v1/token/refresh-token",
        };

        var requestPath = request.RequestUri?.AbsolutePath ?? string.Empty;
        var isExcluded = excludedPaths.Any(path => requestPath.Equals(path, StringComparison.OrdinalIgnoreCase));

        if (!isExcluded && request.Headers.Authorization is null)
        {
            var token = _tokenProvider.GetToken();
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return base.SendAsync(request, cancellationToken);
    }
}

