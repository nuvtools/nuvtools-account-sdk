using System.Net.Http.Json;
using System.Security.Claims;

namespace NuvTools.Account.Client.AspNetCore.UnitTests;

/// <summary>
/// Support acting as a person, as a product reads it: who really acts, which access it is, and whether
/// it may change anything — failing closed on anything malformed.
/// </summary>
[TestFixture]
public class ImpersonationTests
{
    private const string ActorJson = """{"sub":"7d0b2c1e-0000-4000-8000-000000000009","email":"support@nuvtools.test","name":"João Suporte"}""";

    private static readonly Guid ImpersonationId = Guid.Parse("0199f5d2-0000-7000-8000-00000000000a");

    private static ClaimsPrincipal Principal(params (string Type, string Value)[] claims) =>
        new(new ClaimsIdentity(claims.Select(c => new Claim(c.Type, c.Value)), "test"));

    private static void Configured(NuvToolsAccountOptions options)
    {
        options.Authority = TestAccount.Authority;
        options.Audience = TestAccount.Audience;
    }

    /// <summary>The Account writes <c>act</c> as a JSON object; it must survive the scheme readable.</summary>
    [Test]
    public async Task AnImpersonationToken_ThroughTheScheme_NamesTheActor()
    {
        await using var app = await TestHost.StartAsync(Configured);

        var token = TestAccount.Token(extra: new Dictionary<string, object>
        {
            ["act"] = new Dictionary<string, object>
            {
                ["sub"] = "7d0b2c1e-0000-4000-8000-000000000009",
                ["email"] = "support@nuvtools.test",
                ["name"] = "João Suporte"
            },
            ["imp"] = ImpersonationId.ToString(),
            ["imp_mode"] = "full"
        });

        var response = await TestHost.SignInAsync(app, token, TestHost.ActorPath);
        var actor = await response.Content.ReadFromJsonAsync<NuvToolsAccountActor>();

        Assert.That(actor, Is.EqualTo(new NuvToolsAccountActor(
            "7d0b2c1e-0000-4000-8000-000000000009", "support@nuvtools.test", "João Suporte", ImpersonationId,
            NuvToolsAccountImpersonationModes.Full)));
        Assert.That(actor!.AllowsChanges, Is.True);
    }

    [Test]
    public async Task APersonsOwnToken_ThroughTheScheme_HasNoActor()
    {
        await using var app = await TestHost.StartAsync(Configured);

        var response = await TestHost.SignInAsync(app, TestAccount.Token(), TestHost.ActorPath);

        // A minimal API writes no body for a null result.
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
            Assert.That(await response.Content.ReadAsStringAsync(), Is.Empty);
        }
    }

    [Test]
    public void ReadOnly_AllowsNoChanges()
    {
        var actor = Principal(("act", ActorJson), ("imp", ImpersonationId.ToString()), ("imp_mode", "read-only"))
            .GetNuvToolsAccountActor()!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(actor.Mode, Is.EqualTo(NuvToolsAccountImpersonationModes.ReadOnly));
            Assert.That(actor.AllowsChanges, Is.False);
        }
    }

    /// <summary>Only <c>full</c> opens changes: no mode, or one this version does not know, only looks.</summary>
    [TestCase(null)]
    [TestCase("")]
    [TestCase("FULL")]
    [TestCase("admin")]
    public void AnyModeButFull_ReadsAsLookingOnly(string? mode)
    {
        var claims = new List<(string, string)> { ("act", ActorJson), ("imp", ImpersonationId.ToString()) };
        if (mode is not null) claims.Add(("imp_mode", mode));

        Assert.That(Principal([.. claims]).GetNuvToolsAccountActor()!.AllowsChanges, Is.False);
    }

    /// <summary>A token that says support is acting is never read as the person acting themselves.</summary>
    [TestCase("not json")]
    [TestCase("[]")]
    [TestCase("{}")]
    public void AnUnreadableActor_IsStillAnActor(string act)
    {
        var actor = Principal(("act", act), ("imp_mode", "full")).GetNuvToolsAccountActor();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(actor, Is.Not.Null);
            Assert.That(actor!.Subject, Is.Empty);
            Assert.That(actor.ImpersonationId, Is.EqualTo(Guid.Empty));
            Assert.That(actor.AllowsChanges, Is.True);
        }
    }

    [Test]
    public void TheImpersonationAlone_IsAnActor()
    {
        var actor = Principal(("imp", ImpersonationId.ToString())).GetNuvToolsAccountActor();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(actor, Is.Not.Null);
            Assert.That(actor!.ImpersonationId, Is.EqualTo(ImpersonationId));
            Assert.That(actor.AllowsChanges, Is.False);
        }
    }

    [Test]
    public void APersonsOwnToken_HasNoActor()
        => Assert.That(Principal(("sub", "person"), ("email", "person@nuvtools.test")).GetNuvToolsAccountActor(), Is.Null);
}
