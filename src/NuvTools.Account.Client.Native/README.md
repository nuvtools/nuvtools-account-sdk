# NuvTools.Account.Client.Native

Signing in through [Nuv Tools Account](https://nuvtools.com/products/account/) from an application
installed on a device, desktop or mobile: the authorization code flow with PKCE as a **native
client**, through the system browser.

It depends on no UI framework. The application supplies two things: how the browser is opened
(`IAccountBrowser`) and where the grants are kept (`IAccountGrantStore`).

## What it does

- Sends the person to the Account in the system browser and redeems the code that comes back,
  checking that the answer is at the registered address and is the answer to its own request.
- Keeps **one grant for each organization** the person signs in to, so switching between them
  does not go back to the browser.
- Hands out the current access token and renews it when it is about to expire, replacing the
  refresh token the Account rotates.
- Lists the person's organizations (`account-api` scope) and signs out.

## What to know before using it

**The Account asks the person to confirm every sign-in of an installed application**, on a page of
its own: which application, as whom, for which organization. It never authorizes a native client
silently, because any program on the device can claim to be it. So:

- an organization is confirmed in the browser **once per device**, the first time it is chosen;
- after that its grant is renewed without the browser;
- there is no silent sign-in, and nothing here asks for one.

**Open the system browser, never an embedded web view.** In .NET MAUI, `WebAuthenticator` does it.
**Keep the grants in the operating system's protected storage.** In .NET MAUI, `SecureStorage`.
A refresh token is as good as the person's session until it is revoked.

## Registration at the Account

The application is a native client, with addresses in a scheme of its own named after a domain in
reverse:

```json
{
  "ClientId": "apistudio-desktop",
  "DisplayName": "Nuv Tools API Studio",
  "Native": true,
  "RedirectUris": [ "com.nuvtools.apistudio:/callback" ],
  "PostLogoutRedirectUris": [ "com.nuvtools.apistudio:/signed-out" ],
  "Scopes": [ "apistudio-api", "account-api" ]
}
```

The same scheme is registered with the operating system by the application, so the browser's
return reaches it.

## Use

```csharp
var options = new NuvToolsAccountNativeOptions
{
    Authority = "https://account.nuvtools.com/",
    ClientId = "apistudio-desktop",
    RedirectUri = "com.nuvtools.apistudio:/callback",
    PostLogoutRedirectUri = "com.nuvtools.apistudio:/signed-out"
};

options.Scopes.Add("apistudio-api");
options.Scopes.Add("account-api");

// One for the application's lifetime.
var signIn = new NuvToolsAccountNativeSignIn(new HttpClient(), options, browser, grantStore);

var result = await signIn.SignInAsync();                 // the browser, and the confirmation page
var organizations = await signIn.GetOrganizationsAsync();
await signIn.SwitchAsync(organizations.Data![0].OrganizationId);
var token = await signIn.GetAccessTokenAsync();          // renewed when needed
await signIn.SignOutAsync();
```

For the product's own API, `NuvToolsAccountNativeBearerHandler` puts the token on each request and
renews it once when the API refuses it. Attach it only to the client that calls that API.

### The browser, in .NET MAUI

```csharp
public sealed class MauiAccountBrowser : IAccountBrowser
{
    public async Task<Uri?> NavigateAsync(Uri address, Uri callback, CancellationToken cancellationToken)
    {
        try
        {
            var result = await WebAuthenticator.Default.AuthenticateAsync(
                new WebAuthenticatorOptions { Url = address, CallbackUrl = callback }, cancellationToken);

            var query = string.Join('&', result.Properties.Select(e => $"{e.Key}={Uri.EscapeDataString(e.Value)}"));

            return new Uri($"{callback.AbsoluteUri}?{query}");
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }
}
```

### The store, in .NET MAUI

```csharp
public sealed class MauiGrantStore : IAccountGrantStore
{
    private const string Key = "nuvtools.account.grants";

    public Task<string?> ReadAsync(CancellationToken cancellationToken) => SecureStorage.Default.GetAsync(Key);

    public Task WriteAsync(string value, CancellationToken cancellationToken) => SecureStorage.Default.SetAsync(Key, value);

    public Task ClearAsync(CancellationToken cancellationToken)
    {
        SecureStorage.Default.Remove(Key);

        return Task.CompletedTask;
    }
}
```
