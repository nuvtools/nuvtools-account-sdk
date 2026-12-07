namespace NuvTools.Account.Client.AspNetCore;

/// <summary>An image of an organization's visual identity as a file: what a backend draws on a document.</summary>
/// <param name="Content">The file's bytes.</param>
/// <param name="ContentType"><c>image/png</c>, <c>image/jpeg</c> or <c>image/webp</c>.</param>
public record NuvToolsAccountOrganizationImageContent(byte[] Content, string ContentType);
