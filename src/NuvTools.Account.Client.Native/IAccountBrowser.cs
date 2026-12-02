namespace NuvTools.Account.Client.Native;

/// <summary>
/// The person's browser, as the application reaches it: it shows an address of the Account and
/// reports the address the Account sent it back to.
/// </summary>
/// <remarks>
/// <para>
/// <b>Implement it over the system's own authentication session</b> (ASWebAuthenticationSession,
/// the Windows web authentication broker, a custom tab; .NET MAUI's <c>WebAuthenticator</c> wraps
/// them), never over a web view embedded in the application. In the system browser the person sees
/// the Account's real address, their passkeys and password manager work, and the application never
/// sees what they type; an embedded view gives all of that up, and identity providers refuse it.
/// </para>
/// <para>
/// The Account asks the person to confirm every sign-in of an installed application, on a page of
/// its own. That page cannot be skipped from here, and must not be worked around.
/// </para>
/// </remarks>
public interface IAccountBrowser
{
    /// <summary>
    /// Shows <paramref name="address"/> and waits until the browser is sent to an address that
    /// starts with <paramref name="callback"/>.
    /// </summary>
    /// <returns>The address the browser was sent back to, with its query; null when the person closed it.</returns>
    Task<Uri?> NavigateAsync(Uri address, Uri callback, CancellationToken cancellationToken);
}
