namespace NuvTools.Account.Client.AspNetCore;

/// <summary>One image of an organization's visual identity.</summary>
/// <param name="Slot">Which image it is: one of <see cref="NuvToolsAccountOrganizationImageSlots"/>.</param>
/// <param name="ContentType"><c>image/png</c>, <c>image/jpeg</c> or <c>image/webp</c>.</param>
/// <param name="Length">Its size in bytes.</param>
/// <param name="Version">Changes with every upload: a key for whatever the product caches of the image.</param>
/// <param name="Url">
/// Where anybody reads the image without a token — an <c>img</c> element, an e-mail. The address
/// changes with every upload, so what it answers can be cached for good.
/// </param>
public record NuvToolsAccountOrganizationImage(string Slot, string ContentType, int Length, Guid Version, Uri Url);
