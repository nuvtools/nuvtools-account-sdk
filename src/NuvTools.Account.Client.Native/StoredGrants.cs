namespace NuvTools.Account.Client.Native;

/// <summary>What is kept between runs: a grant for each context the person signed in to, and which one is current.</summary>
internal sealed class StoredGrants
{
    /// <summary>The key of the current context in <see cref="Grants"/>; null when signed out.</summary>
    public string? Current { get; set; }

    public Dictionary<string, StoredGrant> Grants { get; set; } = [];
}
