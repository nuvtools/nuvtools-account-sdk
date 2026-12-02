namespace NuvTools.Account.Client.Native;

/// <summary>How an installed application is registered at the Nuv Tools Account.</summary>
public class NuvToolsAccountNativeOptions
{
    /// <summary>The Account's address: <c>https://account.nuvtools.com/</c>.</summary>
    public string Authority { get; set; } = string.Empty;

    /// <summary>The native client the application is registered as.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// Where the Account sends the browser back to, which the operating system hands to the
    /// application: an address in a scheme of the application's own, named after a domain in
    /// reverse (<c>com.nuvtools.apistudio:/callback</c>). It must be the one registered, exactly.
    /// </summary>
    public string RedirectUri { get; set; } = string.Empty;

    /// <summary>Where the Account sends the browser after ending its own session, registered likewise.</summary>
    public string PostLogoutRedirectUri { get; set; } = string.Empty;

    /// <summary>
    /// What is asked for. The identity scopes and <c>offline_access</c> are there already, since an
    /// application that could not renew would send the person to the browser every hour; add the
    /// product's API and, to list the person's organizations, <c>account-api</c>.
    /// </summary>
    public IList<string> Scopes { get; } = ["openid", "profile", "email", "offline_access"];

    /// <summary>The authority as the endpoints hang off it: absolute and ending in a slash.</summary>
    internal Uri AuthorityUri =>
        Uri.TryCreate(Authority, UriKind.Absolute, out var authority)
            ? new Uri(authority.AbsoluteUri.TrimEnd('/') + "/")
            : throw new InvalidOperationException("The Nuv Tools Account authority is not an absolute address.");
}
