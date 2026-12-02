namespace NuvTools.Account.Client.Native;

/// <summary>What renews the tokens of one context, and what ends its session at the Account.</summary>
internal sealed class StoredGrant
{
    public string RefreshToken { get; set; } = string.Empty;

    public string? IdentityToken { get; set; }
}
