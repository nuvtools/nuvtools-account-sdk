namespace NuvTools.Account.Client.AspNetCore;

/// <summary>
/// An Account organization's visual identity, kept once in the Account for every product: what a
/// product dresses the organization's documents and screens with.
/// </summary>
/// <param name="OrganizationId">The Account organization.</param>
/// <param name="PrimaryColor">Its primary brand color, written <c>#RRGGBB</c>; <see langword="null"/> when it set none.</param>
/// <param name="SecondaryColor">Its secondary brand color, written <c>#RRGGBB</c>; <see langword="null"/> when it set none.</param>
/// <param name="Images">The images it uploaded; a slot it left empty is not in the list.</param>
public record NuvToolsAccountOrganizationIdentity(
    Guid OrganizationId,
    string? PrimaryColor,
    string? SecondaryColor,
    IReadOnlyList<NuvToolsAccountOrganizationImage> Images)
{
    /// <summary>The image in a slot (<see cref="NuvToolsAccountOrganizationImageSlots"/>), or <see langword="null"/> when the organization uploaded none.</summary>
    public NuvToolsAccountOrganizationImage? Image(string slot)
        => Images.FirstOrDefault(e => string.Equals(e.Slot, slot, StringComparison.OrdinalIgnoreCase));
}
