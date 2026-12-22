namespace NuvTools.Account.Client.AspNetCore;

/// <summary>
/// Nuv Tools support acting as the token's person, with the consent of the organization's owners.
/// The token's subject is still the person: this says who really acts, so a product can show it,
/// narrow what it allows and record it next to the author.
/// </summary>
/// <param name="Subject">The support person's Account identifier; empty if the token's actor could not be read.</param>
/// <param name="Email">The support person's address; empty if the token's actor could not be read.</param>
/// <param name="Name">The support person's full name, when the token carries one.</param>
/// <param name="ImpersonationId">
/// The Account's record of this access — who, whom, why and for how long — for a product's own audit
/// to point back to; <see cref="Guid.Empty"/> if the token does not name it.
/// </param>
/// <param name="Mode">A <see cref="NuvToolsAccountImpersonationModes"/> value, as the token says it.</param>
public record NuvToolsAccountActor(string Subject, string Email, string? Name, Guid ImpersonationId, string Mode)
{
    /// <summary>
    /// Whether support may change anything. Only <see cref="NuvToolsAccountImpersonationModes.Full"/>
    /// allows it; any other mode, or none, reads as looking only.
    /// </summary>
    public bool AllowsChanges => Mode == NuvToolsAccountImpersonationModes.Full;
}
