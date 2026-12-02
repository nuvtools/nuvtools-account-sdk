using System.Net;
using System.Net.Http.Headers;

namespace NuvTools.Account.Client.Native;

/// <summary>
/// Puts the current context's access token on each request to the product's API, and renews it
/// once when the API answers that it is no good.
/// </summary>
/// <remarks>
/// Attach it only to the client that calls the product's own API. A token sent to any other host
/// would be handing the person's session to it.
/// </remarks>
public sealed class NuvToolsAccountNativeBearerHandler(NuvToolsAccountNativeSignIn signIn) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Kept so the request can be sent a second time: a content can be read only once.
        var body = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(cancellationToken);

        if (await signIn.GetAccessTokenAsync(cancellationToken) is { } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode != HttpStatusCode.Unauthorized) return response;

        // Refused: the token may have been overtaken by a change at the Account. One renewal, one
        // more try; a second refusal is the answer.
        if (await signIn.RenewAccessTokenAsync(cancellationToken) is not { } renewed) return response;

        response.Dispose();

        using var again = new HttpRequestMessage(request.Method, request.RequestUri) { Version = request.Version };

        foreach (var header in request.Headers.Where(header => header.Key != "Authorization"))
            again.Headers.TryAddWithoutValidation(header.Key, header.Value);

        if (body is not null)
        {
            again.Content = new ByteArrayContent(body);

            foreach (var header in request.Content!.Headers)
                again.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        again.Headers.Authorization = new AuthenticationHeaderValue("Bearer", renewed);

        return await base.SendAsync(again, cancellationToken);
    }
}
