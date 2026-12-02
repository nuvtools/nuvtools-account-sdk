using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;

namespace NuvTools.Account.Client.Native.UnitTests;

/// <summary>
/// The Nuv Tools Account as an installed application meets it: the browser that shows its pages,
/// and its token endpoint. It checks what the real one checks about a request, so a client that
/// skipped a step would fail here as it would there.
/// </summary>
internal sealed class FakeAccount : HttpMessageHandler, IAccountBrowser
{
    public const string Authority = "https://account.nuvtools.test/";
    public const string ClientId = "app";
    public const string RedirectUri = "test.nuvtools.app:/callback";
    public const string PostLogoutRedirectUri = "test.nuvtools.app:/signed-out";

    private readonly Dictionary<string, (string Challenge, string Context)> codes = [];
    private readonly Dictionary<string, string> refreshTokens = [];
    private int issued;

    /// <summary>What the person does on the Account's pages: confirm, decline, or close the browser.</summary>
    public Func<Uri, Uri?>? Answer { get; set; }

    /// <summary>The organization the Account chooses when the application asks for no context.</summary>
    public string DefaultContext { get; set; } = NuvToolsAccountNativeSignIn.PersonalContext;

    public bool Unreachable { get; set; }

    public DateTimeOffset Now { get; set; } = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    public List<Uri> Shown { get; } = [];

    public List<Dictionary<string, string>> TokenRequests { get; } = [];

    public List<HttpRequestMessage> ApiRequests { get; } = [];

    public static NuvToolsAccountNativeOptions Options()
    {
        var options = new NuvToolsAccountNativeOptions
        {
            Authority = Authority.TrimEnd('/'),
            ClientId = ClientId,
            RedirectUri = RedirectUri,
            PostLogoutRedirectUri = PostLogoutRedirectUri
        };

        options.Scopes.Add("product-api");
        options.Scopes.Add("account-api");

        return options;
    }

    // ----- the browser -----

    public Task<Uri?> NavigateAsync(Uri address, Uri callback, CancellationToken cancellationToken)
    {
        Shown.Add(address);

        return Task.FromResult(Answer is null ? Confirm(address) : Answer(address));
    }

    /// <summary>The person confirms: back to the application with a code for the request shown.</summary>
    public Uri Confirm(Uri address)
    {
        var query = HttpUtility.ParseQueryString(address.Query);

        if (address.AbsolutePath == "/connect/logout") return new Uri(PostLogoutRedirectUri);

        Assert.That(address.AbsoluteUri, Does.StartWith(Authority + "connect/authorize?"));
        Assert.That(query["client_id"], Is.EqualTo(ClientId));
        Assert.That(query["redirect_uri"], Is.EqualTo(RedirectUri));
        Assert.That(query["response_type"], Is.EqualTo("code"));
        Assert.That(query["code_challenge_method"], Is.EqualTo("S256"));
        Assert.That(query["code_challenge"], Is.Not.Null.And.Not.Empty);
        Assert.That(query["state"], Is.Not.Null.And.Not.Empty);
        Assert.That(query["prompt"], Is.Null, "A native client is never authorized silently, so it must never ask to be.");

        var code = "code-" + Guid.NewGuid().ToString("N");

        codes[code] = (query["code_challenge"]!, query["context"] ?? DefaultContext);

        return new Uri($"{RedirectUri}?code={code}&state={Uri.EscapeDataString(query["state"]!)}");
    }

    public static Uri Decline(Uri address) =>
        new($"{RedirectUri}?error=access_denied&state={Uri.EscapeDataString(HttpUtility.ParseQueryString(address.Query)["state"]!)}");

    // ----- the token endpoint and the API -----

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Unreachable) throw new HttpRequestException("The Account cannot be reached.");

        if (request.RequestUri!.AbsolutePath != "/connect/token")
        {
            ApiRequests.Add(request);

            return request.Headers.Authorization?.Scheme == "Bearer"
                ? Json(new { succeeded = true, data = new object[]
                {
                    new { kind = "personal" },
                    new { kind = "organization", organizationId = Alpha, organizationName = "Alpha", role = 3 },
                    new { kind = "organization", organizationId = Beta, organizationName = "Beta", role = 1 }
                } })
                : new HttpResponseMessage(HttpStatusCode.Unauthorized);
        }

        var form = HttpUtility.ParseQueryString(await request.Content!.ReadAsStringAsync(cancellationToken));
        var fields = form.AllKeys.ToDictionary(key => key!, key => form[key]!);

        TokenRequests.Add(fields);

        if (fields["client_id"] != ClientId) return Refused();

        switch (fields["grant_type"])
        {
            case "authorization_code":
                if (!codes.Remove(fields["code"], out var code)
                    || fields["redirect_uri"] != RedirectUri
                    || Challenge(fields["code_verifier"]) != code.Challenge)
                    return Refused();

                return Tokens(code.Context);

            case "refresh_token":
                // Spent on use: the one it is exchanged for is the only one good afterwards.
                return refreshTokens.Remove(fields["refresh_token"], out var context) ? Tokens(context) : Refused();

            default:
                return Refused();
        }
    }

    public static readonly Guid Alpha = new("aaaaaaaa-0000-0000-0000-000000000001");
    public static readonly Guid Beta = new("bbbbbbbb-0000-0000-0000-000000000002");

    /// <summary>Ends every grant, as removing the person or a new password would.</summary>
    public void RevokeEverything() => refreshTokens.Clear();

    private HttpResponseMessage Tokens(string context)
    {
        var refresh = $"refresh-{++issued}";

        refreshTokens[refresh] = context;

        return Json(new
        {
            access_token = Jwt(context, Now.AddHours(1)),
            id_token = Jwt(context, Now.AddHours(1)),
            refresh_token = refresh
        });
    }

    /// <summary>A token shaped as the Account's: unsigned here, since the application never validates it.</summary>
    private string Jwt(string context, DateTimeOffset expires)
    {
        var organization = Guid.TryParse(context, out var organizationId);

        var payload = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["sub"] = "person",
            ["exp"] = expires.ToUnixTimeSeconds(),
            ["jti"] = ++issued,
            ["ctx"] = organization ? "organization" : "personal",
            ["org"] = organization ? organizationId.ToString() : null
        });

        return $"e30.{Base64Url(Encoding.UTF8.GetBytes(payload))}.signature";
    }

    private static string Challenge(string verifier) => Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static HttpResponseMessage Refused() =>
        new(HttpStatusCode.BadRequest) { Content = new StringContent("""{"error":"invalid_grant"}""") };

    private static HttpResponseMessage Json(object body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };
}
