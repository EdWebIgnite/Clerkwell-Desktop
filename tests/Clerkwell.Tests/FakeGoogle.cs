using System.Net;
using System.Text;

namespace Clerkwell.Tests;

/// <summary>
/// Stands in for Google: answers the token endpoint with a token (and the scopes given) and every other request
/// from <see cref="Answer"/>, keeping what was asked so a test can check it. Nothing reaches the internet.
/// </summary>
public sealed class FakeGoogle(string scopes = "openid email https://www.googleapis.com/auth/calendar.events https://www.googleapis.com/auth/calendar.readonly") : HttpMessageHandler
{
    public List<(HttpMethod Method, string Url, string? Body)> Asked { get; } = [];
    public int TokenCalls { get; private set; }
    public HttpStatusCode TokenStatus { get; set; } = HttpStatusCode.OK;

    /// <summary>The reply to a request (method, url), or null for 404.</summary>
    public Func<HttpMethod, string, string?, (HttpStatusCode Status, string Json)?> Answer { get; set; } = (_, _, _) => (HttpStatusCode.OK, "{}");

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.ToString();
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        if (url.StartsWith("https://oauth2.googleapis.com/token", StringComparison.Ordinal))
        {
            TokenCalls++;
            return TokenStatus != HttpStatusCode.OK ? new HttpResponseMessage(TokenStatus)
                : Json(HttpStatusCode.OK, $$"""{"access_token":"access-{{TokenCalls}}","expires_in":3600,"scope":"{{scopes}}"}""");
        }
        Asked.Add((request.Method, url, body));
        if (request.Headers.Authorization?.Parameter is not { Length: > 0 })
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        return Answer(request.Method, url, body) is { } reply ? Json(reply.Status, reply.Json) : new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
