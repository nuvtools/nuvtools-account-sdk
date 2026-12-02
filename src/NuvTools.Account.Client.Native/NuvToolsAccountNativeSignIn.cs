using NuvTools.Common.ResultWrapper;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;
using NuvMessages = NuvTools.Resources.Messages;

namespace NuvTools.Account.Client.Native;

/// <summary>
/// Signs an installed application in through Nuv Tools Account, as a native client: the
/// authorization code flow with PKCE through the system browser, one grant kept for each
/// organization the person signs in to, and the access token renewed from it.
/// </summary>
/// <remarks>
/// <para>
/// <b>Every interactive sign-in shows the Account's own confirmation page</b>, where the person
/// sees which application is asking, as whom and for which organization, and says yes. The Account
/// never authorizes a native client silently, because any program on the device can claim to be
/// it. So an organization is confirmed once on a device, the first time it is chosen; after that
/// its grant is renewed without the browser, until the person signs out or the Account ends it.
/// </para>
/// <para>
/// Access tokens are kept in memory only. What reaches <see cref="IAccountGrantStore"/> is the
/// refresh token of each context, which is why the store must be the operating system's protected
/// one.
/// </para>
/// <para>
/// One instance for the application's lifetime: it holds the tokens in memory and serializes
/// renewals, so two requests that find the token expired renew it once.
/// </para>
/// </remarks>
public sealed class NuvToolsAccountNativeSignIn(
    HttpClient http,
    NuvToolsAccountNativeOptions options,
    IAccountBrowser browser,
    IAccountGrantStore store,
    TimeProvider? timeProvider = null) : IDisposable
{
    /// <summary>The context of a person acting for themselves, as the Account names it.</summary>
    public const string PersonalContext = "personal";

    private readonly TimeProvider time = timeProvider ?? TimeProvider.System;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Dictionary<string, string> accessTokens = new(StringComparer.Ordinal);

    private StoredGrants? grants;

    /// <summary>Whether a grant is kept for the current context, so a token can be asked for without the browser.</summary>
    public async Task<bool> IsSignedInAsync(CancellationToken cancellationToken = default) =>
        await WithGrantsAsync(state => state.Current is not null && state.Grants.ContainsKey(state.Current), cancellationToken);

    /// <summary>
    /// The organization the application is working in, or null for the person's own context or when
    /// nobody is signed in (<see cref="IsSignedInAsync"/> tells the two apart).
    /// </summary>
    public async Task<Guid?> GetCurrentOrganizationAsync(CancellationToken cancellationToken = default) =>
        await WithGrantsAsync(state => Guid.TryParse(state.Current, out var organizationId) ? organizationId : (Guid?)null, cancellationToken);

    /// <summary>
    /// Signs in through the browser. With no <paramref name="organizationId"/> the Account decides
    /// the context: the organization of somebody who belongs to one, the person's own otherwise.
    /// </summary>
    public Task<IResult> SignInAsync(Guid? organizationId = null, CancellationToken cancellationToken = default) =>
        AuthorizeAsync(organizationId?.ToString(), cancellationToken);

    /// <summary>
    /// Works in another organization, or in the person's own context when
    /// <paramref name="organizationId"/> is null. Without the browser when that context was signed
    /// in to before on this device and its grant still stands; through the browser, and the
    /// Account's confirmation page, the first time.
    /// </summary>
    public async Task<IResult> SwitchAsync(Guid? organizationId, CancellationToken cancellationToken = default)
    {
        var key = organizationId?.ToString() ?? PersonalContext;

        await gate.WaitAsync(cancellationToken);

        try
        {
            var state = await LoadAsync(cancellationToken);

            if (state.Grants.ContainsKey(key))
            {
                var previous = state.Current;

                state.Current = key;

                // The grant is what says the person is still there and still in the organization.
                if (await CurrentTokenAsync(state, cancellationToken) is not null)
                {
                    await SaveAsync(state, cancellationToken);

                    return Result.Success();
                }

                // Refused: the grant was dropped. Stay where the person was and ask the Account.
                state.Current = previous is not null && state.Grants.ContainsKey(previous) ? previous : null;
                await SaveAsync(state, cancellationToken);
            }
        }
        finally
        {
            gate.Release();
        }

        return await AuthorizeAsync(key, cancellationToken);
    }

    /// <summary>
    /// The access token of the current context, renewed when it is about to expire; null when
    /// nobody is signed in, the grant was refused, or the Account cannot be reached right now.
    /// </summary>
    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);

        try
        {
            return await CurrentTokenAsync(await LoadAsync(cancellationToken), cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Renews the current context's access token whatever its expiry says: for when the API refused
    /// it, because the person's role or the organization's plan changed since it was issued.
    /// </summary>
    public async Task<string?> RenewAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);

        try
        {
            var state = await LoadAsync(cancellationToken);

            if (state.Current is not null) accessTokens.Remove(state.Current);

            return await CurrentTokenAsync(state, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The person's organizations at the Account, for a switcher. Needs the <c>account-api</c> scope.</summary>
    public async Task<IResult<IReadOnlyList<NuvToolsAccountOrganization>>> GetOrganizationsAsync(CancellationToken cancellationToken = default)
    {
        if (await GetAccessTokenAsync(cancellationToken) is not { } accessToken)
            return Result<IReadOnlyList<NuvToolsAccountOrganization>>.Fail(NuvMessages.AccessDenied);

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(options.AuthorityUri, "api/v1/me/contexts"));

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        try
        {
            using var response = await http.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
                return Result<IReadOnlyList<NuvToolsAccountOrganization>>.Fail(NuvMessages.AccessDenied);

            var contexts = await response.Content.ReadFromJsonAsync<AccountContextsResponse>(cancellationToken);

            IReadOnlyList<NuvToolsAccountOrganization> organizations = [.. (contexts?.Data ?? [])
                .Where(context => context.Kind == "organization" && context.OrganizationId is not null)
                .Select(context => new NuvToolsAccountOrganization(
                    context.OrganizationId!.Value, context.OrganizationName ?? string.Empty, RoleName(context.Role)))];

            return Result<IReadOnlyList<NuvToolsAccountOrganization>>.Success(organizations);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return Result<IReadOnlyList<NuvToolsAccountOrganization>>.Fail(NuvMessages.TheOperationCouldNotBePerformed);
        }
    }

    /// <summary>
    /// Forgets every grant kept on this device. With <paramref name="endAccountSession"/> the browser
    /// is also sent to the Account to end its session there, so the next sign-in asks for the
    /// credentials again; without it only this application is signed out.
    /// </summary>
    public async Task SignOutAsync(bool endAccountSession = false, CancellationToken cancellationToken = default)
    {
        string? identityToken;

        await gate.WaitAsync(cancellationToken);

        try
        {
            var state = await LoadAsync(cancellationToken);

            identityToken = state.Current is not null && state.Grants.TryGetValue(state.Current, out var grant) ? grant.IdentityToken : null;

            // Forgotten first: whatever the browser does next, this device holds nothing.
            accessTokens.Clear();
            grants = new StoredGrants();

            await store.ClearAsync(cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        if (!endAccountSession || string.IsNullOrWhiteSpace(options.PostLogoutRedirectUri)) return;

        var address = Address(new Uri(options.AuthorityUri, "connect/logout"),
            ("client_id", options.ClientId),
            ("post_logout_redirect_uri", options.PostLogoutRedirectUri),
            ("id_token_hint", identityToken));

        await browser.NavigateAsync(address, new Uri(options.PostLogoutRedirectUri), cancellationToken);
    }

    public void Dispose() => gate.Dispose();

    // ----- the flow -----

    private async Task<IResult> AuthorizeAsync(string? context, CancellationToken cancellationToken)
    {
        var redirectUri = new Uri(options.RedirectUri, UriKind.Absolute);
        var state = Pkce.NewValue();
        var verifier = Pkce.NewValue();

        // No prompt=none, ever: the Account would refuse it, and rightly.
        var address = Address(new Uri(options.AuthorityUri, "connect/authorize"),
            ("client_id", options.ClientId),
            ("response_type", "code"),
            ("scope", string.Join(' ', options.Scopes.Distinct(StringComparer.Ordinal))),
            ("redirect_uri", options.RedirectUri),
            ("state", state),
            ("code_challenge", Pkce.Challenge(verifier)),
            ("code_challenge_method", "S256"),
            ("context", context));

        var callback = await browser.NavigateAsync(address, redirectUri, cancellationToken);

        // Closed without an answer.
        if (callback is null) return Result.Fail(NuvMessages.AccessDenied);

        // Only the address that was registered, and only the answer to this very request: a
        // response another program slipped in carries neither.
        if (!callback.AbsoluteUri.StartsWith(redirectUri.AbsoluteUri, StringComparison.Ordinal)) return Result.Fail(NuvMessages.AccessDenied);

        var query = HttpUtility.ParseQueryString(callback.Query);

        if (query["state"] is not { } returned
            || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(returned), Encoding.UTF8.GetBytes(state)))
            return Result.Fail(NuvMessages.AccessDenied);

        // The person declined on the confirmation page, or the Account refused: there is no code.
        if (query["code"] is not { Length: > 0 } code) return Result.Fail(NuvMessages.AccessDenied);

        AccountTokenResponse? tokens;

        try
        {
            using var redeemed = await http.PostAsync(new Uri(options.AuthorityUri, "connect/token"), new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["redirect_uri"] = options.RedirectUri,
                ["client_id"] = options.ClientId,
                ["code_verifier"] = verifier
            }), cancellationToken);

            if (!redeemed.IsSuccessStatusCode) return Result.Fail(NuvMessages.AccessDenied);

            tokens = await redeemed.Content.ReadFromJsonAsync<AccountTokenResponse>(cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return Result.Fail(NuvMessages.TheOperationCouldNotBePerformed);
        }

        // Without a refresh token the application could not renew, and would be back in the browser
        // within the hour: that is a registration without offline_access, not a sign-in.
        if (string.IsNullOrEmpty(tokens?.AccessToken) || string.IsNullOrEmpty(tokens.RefreshToken))
            return Result.Fail(NuvMessages.AccessDenied);

        // The context the Account issued the token for, not the one that was asked: with nothing
        // asked, the Account chose.
        var key = TokenClaims.OrganizationOf(tokens.AccessToken)?.ToString() ?? PersonalContext;

        await gate.WaitAsync(cancellationToken);

        try
        {
            var kept = await LoadAsync(cancellationToken);

            kept.Grants[key] = new StoredGrant { RefreshToken = tokens.RefreshToken, IdentityToken = tokens.IdentityToken };
            kept.Current = key;
            accessTokens[key] = tokens.AccessToken;

            await SaveAsync(kept, cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        return Result.Success();
    }

    /// <summary>The current context's token, from memory or renewed. Called inside the gate.</summary>
    private async Task<string?> CurrentTokenAsync(StoredGrants state, CancellationToken cancellationToken)
    {
        if (state.Current is not { } key || !state.Grants.TryGetValue(key, out var grant)) return null;

        if (accessTokens.TryGetValue(key, out var token) && !TokenClaims.HasExpired(token, time.GetUtcNow())) return token;

        accessTokens.Remove(key);

        try
        {
            using var renewed = await http.PostAsync(new Uri(options.AuthorityUri, "connect/token"), new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = grant.RefreshToken,
                ["client_id"] = options.ClientId
            }), cancellationToken);

            if (renewed.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                // Spent, expired or revoked: the person was removed, changed their password, or the
                // organization now asks for more than this grant proved. The grant is no good.
                state.Grants.Remove(key);

                if (state.Current == key) state.Current = null;

                await SaveAsync(state, cancellationToken);

                return null;
            }

            // Anything else is the Account having a bad moment: the grant is kept for the next try.
            if (!renewed.IsSuccessStatusCode) return null;

            var tokens = await renewed.Content.ReadFromJsonAsync<AccountTokenResponse>(cancellationToken);

            if (string.IsNullOrEmpty(tokens?.AccessToken)) return null;

            // The Account rotates the refresh token on each use: the new one replaces the spent one
            // before anything else can ask for a renewal.
            if (!string.IsNullOrEmpty(tokens.RefreshToken)) grant.RefreshToken = tokens.RefreshToken;
            if (!string.IsNullOrEmpty(tokens.IdentityToken)) grant.IdentityToken = tokens.IdentityToken;

            await SaveAsync(state, cancellationToken);

            return accessTokens[key] = tokens.AccessToken;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            // The Account is unreachable: the grant is kept for the next try.
            return null;
        }
    }

    // ----- what is kept -----

    private async Task<T> WithGrantsAsync<T>(Func<StoredGrants, T> read, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);

        try
        {
            return read(await LoadAsync(cancellationToken));
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<StoredGrants> LoadAsync(CancellationToken cancellationToken)
    {
        if (grants is not null) return grants;

        try
        {
            var kept = await store.ReadAsync(cancellationToken);

            grants = string.IsNullOrEmpty(kept) ? new StoredGrants() : JsonSerializer.Deserialize<StoredGrants>(kept) ?? new StoredGrants();
        }
        catch (JsonException)
        {
            // Something else wrote there, or an older version did: nothing usable is kept.
            grants = new StoredGrants();
        }

        return grants;
    }

    private Task SaveAsync(StoredGrants state, CancellationToken cancellationToken) =>
        store.WriteAsync(JsonSerializer.Serialize(state), cancellationToken);

    private static string RoleName(int? role) => role switch
    {
        3 => "Owner",
        2 => "Billing",
        _ => "Member"
    };

    private static Uri Address(Uri endpoint, params (string Name, string? Value)[] parameters) =>
        new(endpoint.AbsoluteUri + "?" + string.Join('&', parameters
            .Where(parameter => !string.IsNullOrEmpty(parameter.Value))
            .Select(parameter => $"{parameter.Name}={Uri.EscapeDataString(parameter.Value!)}")));
}
