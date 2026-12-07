using Microsoft.Extensions.Logging.Abstractions;
using System.Net;

namespace NuvTools.Account.Client.AspNetCore.UnitTests;

/// <summary>
/// An organization's visual identity as a product reads it: the identity with its images' addresses,
/// and an image's file, telling "none uploaded" from "could not ask".
/// </summary>
[TestFixture]
public class OrganizationIdentityTests
{
    private static readonly Guid Organization = Guid.Parse("0199f5d2-0000-7000-8000-0000000000b1");

    private const string IdentityJson = """
        {"succeeded":true,"data":{"organizationId":"0199f5d2-0000-7000-8000-0000000000b1","primaryColor":"#1A73E8","secondaryColor":null,
        "images":[{"slot":"logo","contentType":"image/png","length":3,"version":"0199f5d2-0000-7000-8000-0000000000d1",
        "url":"https://account.nuvtools.test/api/v1/organizations/0199f5d2-0000-7000-8000-0000000000b1/identity/images/logo?v=0199f5d2000070008000000000000d1"}]}}
        """;

    private StubAccount account = null!;
    private NuvToolsAccountApiOptions options = null!;

    [SetUp]
    public void CreateAccount()
    {
        account = new StubAccount();
        options = new NuvToolsAccountApiOptions { BaseUrl = "https://account.nuvtools.test" };
    }

    [TearDown]
    public void Dispose() => account.Dispose();

    private NuvToolsAccountApiClient Client() =>
        new(new HttpClient(account, disposeHandler: false) { BaseAddress = new Uri("https://account.nuvtools.test/") }, options,
            NullLogger<NuvToolsAccountApiClient>.Instance);

    [Test]
    public async Task TheIdentity_IsReadFromTheOrganizationsRoute_WithItsImages()
    {
        account.Body = IdentityJson;

        var identity = await Client().GetOrganizationIdentityAsync(Organization);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(identity.Succeeded, Is.True);
            Assert.That(identity.Data!.PrimaryColor, Is.EqualTo("#1A73E8"));
            Assert.That(identity.Data.SecondaryColor, Is.Null);
            Assert.That(identity.Data.Image(NuvToolsAccountOrganizationImageSlots.Logo)?.Url.AbsolutePath, Does.EndWith("/identity/images/logo"));
            Assert.That(identity.Data.Image(NuvToolsAccountOrganizationImageSlots.Symbol), Is.Null);
            Assert.That(account.Requests.Single().PathAndQuery, Is.EqualTo($"/api/v1/products/organizations/{Organization}/identity"));
        }
    }

    [Test]
    public async Task AnImage_IsReadAsAFile()
    {
        account.File = ([0x89, 0x50, 0x4E], "image/png");

        var image = await Client().GetOrganizationImageAsync(Organization, NuvToolsAccountOrganizationImageSlots.LogoDark);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(image.Succeeded, Is.True);
            Assert.That(image.Data!.Content, Is.EqualTo(new byte[] { 0x89, 0x50, 0x4E }));
            Assert.That(image.Data.ContentType, Is.EqualTo("image/png"));
            Assert.That(account.Requests.Single().PathAndQuery, Is.EqualTo($"/api/v1/products/organizations/{Organization}/identity/images/logo-dark"));
        }
    }

    [Test]
    public async Task AnEmptySlot_IsNotFound_AndAnAccountThatCannotAnswer_IsNot()
    {
        account.Status = HttpStatusCode.NotFound;
        var missing = await Client().GetOrganizationImageAsync(Organization, NuvToolsAccountOrganizationImageSlots.Symbol);

        account.Status = HttpStatusCode.InternalServerError;
        var failing = await Client().GetOrganizationImageAsync(Organization, NuvToolsAccountOrganizationImageSlots.Symbol);

        account.Unreachable = true;
        var unreachable = await Client().GetOrganizationImageAsync(Organization, NuvToolsAccountOrganizationImageSlots.Symbol);

        options.BaseUrl = string.Empty;
        var unconfigured = await Client().GetOrganizationImageAsync(Organization, NuvToolsAccountOrganizationImageSlots.Symbol);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(missing.ContainsNotFound, Is.True);
            Assert.That(failing.Succeeded, Is.False);
            Assert.That(failing.ContainsNotFound, Is.False);
            Assert.That(unreachable.Succeeded, Is.False);
            Assert.That(unreachable.ContainsNotFound, Is.False);
            Assert.That(unconfigured.Succeeded, Is.False);
            Assert.That(account.Requests, Has.Count.EqualTo(3), "Unconfigured, nothing is sent.");
        }
    }
}
