namespace NuvTools.Account.Client.Native;

/// <summary>
/// Where the application keeps what lets it renew its tokens between runs: one opaque text, which
/// holds a refresh token for each organization the person has signed in to.
/// </summary>
/// <remarks>
/// <b>Implement it over the operating system's protected storage</b> (the Keychain, the Windows
/// credential locker or DPAPI; .NET MAUI's <c>SecureStorage</c> wraps them). A refresh token is as
/// good as the person's session until it is revoked: never write it to a plain file, a preferences
/// store or a log. Access tokens are not handed to the store at all; they live in memory.
/// </remarks>
public interface IAccountGrantStore
{
    /// <summary>What was last written, or null when nothing is kept.</summary>
    Task<string?> ReadAsync(CancellationToken cancellationToken);

    Task WriteAsync(string value, CancellationToken cancellationToken);

    Task ClearAsync(CancellationToken cancellationToken);
}
