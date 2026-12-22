namespace NuvTools.Account.Client.AspNetCore;

/// <summary>The values of <see cref="NuvToolsAccountClaims.ImpersonationMode"/>.</summary>
public static class NuvToolsAccountImpersonationModes
{
    /// <summary>Support may look, and change nothing.</summary>
    public const string ReadOnly = "read-only";

    /// <summary>Support may act with the person's own permissions.</summary>
    public const string Full = "full";
}
