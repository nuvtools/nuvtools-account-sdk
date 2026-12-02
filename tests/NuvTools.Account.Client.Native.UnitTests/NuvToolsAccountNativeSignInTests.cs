using System.Net;
using System.Web;

namespace NuvTools.Account.Client.Native.UnitTests;

[TestFixture]
public class NuvToolsAccountNativeSignInTests
{
    private sealed class Clock(FakeAccount account) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => account.Now;
    }

    private FakeAccount account = null!;
    private InMemoryGrantStore store = null!;
    private HttpClient http = null!;

    [SetUp]
    public void Start()
    {
        account = new FakeAccount();
        store = new InMemoryGrantStore();
        http = new HttpClient(account, disposeHandler: false);
    }

    [TearDown]
    public void Stop()
    {
        http.Dispose();
        account.Dispose();
    }

    /// <summary>The application, started: a new one over the same store is the application restarted.</summary>
    private NuvToolsAccountNativeSignIn App() => new(http, FakeAccount.Options(), account, store, new Clock(account));

    // ----- signing in -----

    [Test]
    public async Task SigningIn_GoesThroughTheBrowserWithAProofKeyAndRedeemsTheCodeWithIt()
    {
        using var app = App();

        var result = await app.SignInAsync();

        Assert.That(result.Succeeded, Is.True);
        Assert.That(account.Shown, Has.Count.EqualTo(1));

        var asked = HttpUtility.ParseQueryString(account.Shown[0].Query);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(asked["scope"], Is.EqualTo("openid profile email offline_access product-api account-api"));
            Assert.That(asked["context"], Is.Null);
            Assert.That(account.TokenRequests.Single()["grant_type"], Is.EqualTo("authorization_code"));
            Assert.That(await app.IsSignedInAsync(), Is.True);
            Assert.That(await app.GetCurrentOrganizationAsync(), Is.Null);
            Assert.That(await app.GetAccessTokenAsync(), Is.Not.Null);
        }
    }

    [Test]
    public async Task TheContextIsTheOneTheAccountIssuedTheTokenFor()
    {
        // Somebody who belongs to an organization asks for no context and is given theirs.
        account.DefaultContext = FakeAccount.Alpha.ToString();

        using var app = App();

        await app.SignInAsync();

        Assert.That(await app.GetCurrentOrganizationAsync(), Is.EqualTo(FakeAccount.Alpha));
    }

    [Test]
    public async Task OnlyTheRefreshTokenIsKeptOnTheDevice()
    {
        using var app = App();

        await app.SignInAsync();

        var accessToken = await app.GetAccessTokenAsync();

        Assert.That(store.Value, Does.Contain("refresh-"));
        Assert.That(store.Value, Does.Not.Contain(accessToken!));
    }

    [Test]
    public async Task DecliningOnTheAccountsPage_SignsNobodyIn()
    {
        account.Answer = FakeAccount.Decline;

        using var app = App();

        var result = await app.SignInAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Succeeded, Is.False);
            Assert.That(account.TokenRequests, Is.Empty);
            Assert.That(await app.IsSignedInAsync(), Is.False);
            Assert.That(store.Value, Is.Null);
        }
    }

    [Test]
    public async Task ClosingTheBrowser_SignsNobodyIn()
    {
        account.Answer = _ => null;

        using var app = App();

        Assert.That((await app.SignInAsync()).Succeeded, Is.False);
        Assert.That(await app.GetAccessTokenAsync(), Is.Null);
    }

    [Test]
    public async Task AnAnswerThatIsNotToThisRequest_IsRefusedBeforeAnythingIsRedeemed()
    {
        // Another program on the device hands the application a response of its own making.
        account.Answer = address =>
        {
            var genuine = account.Confirm(address);

            return new Uri(genuine.AbsoluteUri.Replace(HttpUtility.ParseQueryString(genuine.Query)["state"]!, "somebody-elses-state", StringComparison.Ordinal));
        };

        using var app = App();

        Assert.That((await app.SignInAsync()).Succeeded, Is.False);
        Assert.That(account.TokenRequests, Is.Empty);
    }

    [TestCase("https://attacker.nuvtools.test/callback")]
    [TestCase("other.app:/callback")]
    [TestCase("test.nuvtools.application:/callback")]
    public async Task AnAnswerAtAnotherAddress_IsRefusedBeforeAnythingIsRedeemed(string elsewhere)
    {
        account.Answer = address =>
        {
            var genuine = account.Confirm(address);

            return new Uri(elsewhere + genuine.Query);
        };

        using var app = App();

        Assert.That((await app.SignInAsync()).Succeeded, Is.False);
        Assert.That(account.TokenRequests, Is.Empty);
    }

    // ----- renewing -----

    [Test]
    public async Task ATokenStillGood_IsHandedOutWithoutAskingTheAccount()
    {
        using var app = App();

        await app.SignInAsync();

        var first = await app.GetAccessTokenAsync();
        var second = await app.GetAccessTokenAsync();

        Assert.That(second, Is.EqualTo(first));
        Assert.That(account.TokenRequests, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task AnExpiredToken_IsRenewedAndTheSpentRefreshTokenReplaced()
    {
        using var app = App();

        await app.SignInAsync();

        var first = await app.GetAccessTokenAsync();
        var keptBefore = store.Value;

        account.Now = account.Now.AddHours(2);

        var renewed = await app.GetAccessTokenAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(renewed, Is.Not.Null.And.Not.EqualTo(first));
            Assert.That(account.TokenRequests[^1]["grant_type"], Is.EqualTo("refresh_token"));
            Assert.That(store.Value, Is.Not.EqualTo(keptBefore));
            Assert.That(account.Shown, Has.Count.EqualTo(1), "Renewing does not open the browser.");
        }

        // And the one kept is the new one: the next renewal works too.
        account.Now = account.Now.AddHours(2);

        Assert.That(await app.GetAccessTokenAsync(), Is.Not.Null);
    }

    [Test]
    public async Task AfterARestart_TheApplicationCarriesOnWithoutTheBrowser()
    {
        using (var app = App())
        {
            await app.SignInAsync(FakeAccount.Alpha);
        }

        using var restarted = App();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await restarted.IsSignedInAsync(), Is.True);
            Assert.That(await restarted.GetCurrentOrganizationAsync(), Is.EqualTo(FakeAccount.Alpha));
            Assert.That(await restarted.GetAccessTokenAsync(), Is.Not.Null);
            Assert.That(account.Shown, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task AGrantTheAccountEnded_IsForgotten()
    {
        using var app = App();

        await app.SignInAsync();

        account.RevokeEverything();
        account.Now = account.Now.AddHours(2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await app.GetAccessTokenAsync(), Is.Null);
            Assert.That(await app.IsSignedInAsync(), Is.False);
            Assert.That(store.Value, Does.Not.Contain("refresh-"));
        }
    }

    [Test]
    public async Task WhenTheAccountCannotBeReached_TheGrantIsKeptForTheNextTry()
    {
        using var app = App();

        await app.SignInAsync();

        account.Now = account.Now.AddHours(2);
        account.Unreachable = true;

        Assert.That(await app.GetAccessTokenAsync(), Is.Null);
        Assert.That(await app.IsSignedInAsync(), Is.True);

        account.Unreachable = false;

        Assert.That(await app.GetAccessTokenAsync(), Is.Not.Null);
    }

    [Test]
    public async Task RenewingOnPurpose_AsksTheAccountEvenForATokenStillGood()
    {
        using var app = App();

        await app.SignInAsync();

        var first = await app.GetAccessTokenAsync();
        var renewed = await app.RenewAccessTokenAsync();

        Assert.That(renewed, Is.Not.Null.And.Not.EqualTo(first));
    }

    // ----- organizations -----

    [Test]
    public async Task AnOrganizationIsConfirmedInTheBrowserOnce_AndSwitchedToWithoutItAfterwards()
    {
        using var app = App();

        await app.SignInAsync();

        // The first time on this device: through the browser, asking for that organization.
        Assert.That((await app.SwitchAsync(FakeAccount.Alpha)).Succeeded, Is.True);
        Assert.That(account.Shown, Has.Count.EqualTo(2));
        Assert.That(HttpUtility.ParseQueryString(account.Shown[1].Query)["context"], Is.EqualTo(FakeAccount.Alpha.ToString()));
        Assert.That(await app.GetCurrentOrganizationAsync(), Is.EqualTo(FakeAccount.Alpha));

        var alphaToken = await app.GetAccessTokenAsync();

        // Back to the person's own context, and to the organization again: both are kept.
        Assert.That((await app.SwitchAsync(null)).Succeeded, Is.True);
        Assert.That(await app.GetCurrentOrganizationAsync(), Is.Null);
        Assert.That(await app.GetAccessTokenAsync(), Is.Not.EqualTo(alphaToken));

        Assert.That((await app.SwitchAsync(FakeAccount.Alpha)).Succeeded, Is.True);
        Assert.That(await app.GetAccessTokenAsync(), Is.EqualTo(alphaToken));

        Assert.That(account.Shown, Has.Count.EqualTo(2), "Neither switch opened the browser again.");
    }

    [Test]
    public async Task SwitchingToAnOrganizationWhoseGrantEnded_GoesBackThroughTheBrowser()
    {
        using var app = App();

        await app.SignInAsync();
        await app.SwitchAsync(FakeAccount.Alpha);
        await app.SwitchAsync(null);

        account.RevokeEverything();
        account.Now = account.Now.AddHours(2);

        Assert.That((await app.SwitchAsync(FakeAccount.Alpha)).Succeeded, Is.True);
        Assert.That(account.Shown, Has.Count.EqualTo(3));
        Assert.That(await app.GetCurrentOrganizationAsync(), Is.EqualTo(FakeAccount.Alpha));
    }

    [Test]
    public async Task DecliningASwitch_LeavesThePersonWhereTheyWere()
    {
        using var app = App();

        await app.SignInAsync(FakeAccount.Alpha);

        account.Answer = FakeAccount.Decline;

        Assert.That((await app.SwitchAsync(FakeAccount.Beta)).Succeeded, Is.False);
        Assert.That(await app.GetCurrentOrganizationAsync(), Is.EqualTo(FakeAccount.Alpha));
        Assert.That(await app.GetAccessTokenAsync(), Is.Not.Null);
    }

    [Test]
    public async Task ThePersonsOrganizations_AreReadWithTheirToken()
    {
        using var app = App();

        await app.SignInAsync();

        var organizations = await app.GetOrganizationsAsync();

        Assert.That(organizations.Data!.Select(e => (e.OrganizationId, e.Name, e.Role)), Is.EqualTo(new[]
        {
            (FakeAccount.Alpha, "Alpha", "Owner"),
            (FakeAccount.Beta, "Beta", "Member")
        }));
        Assert.That(account.ApiRequests.Single().RequestUri!.AbsoluteUri, Is.EqualTo(FakeAccount.Authority + "api/v1/me/contexts"));
    }

    [Test]
    public async Task NobodySignedIn_HasNoOrganizationsAndNoToken()
    {
        using var app = App();

        Assert.That((await app.GetOrganizationsAsync()).Succeeded, Is.False);
        Assert.That(await app.GetAccessTokenAsync(), Is.Null);
        Assert.That(account.ApiRequests, Is.Empty);
    }

    // ----- signing out -----

    [Test]
    public async Task SigningOut_ForgetsEveryGrantOnTheDevice()
    {
        using var app = App();

        await app.SignInAsync();
        await app.SwitchAsync(FakeAccount.Alpha);
        await app.SignOutAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(store.Value, Is.Null);
            Assert.That(await app.IsSignedInAsync(), Is.False);
            Assert.That(await app.GetAccessTokenAsync(), Is.Null);
            Assert.That(account.Shown, Has.Count.EqualTo(2), "Signing out of the application alone does not open the browser.");
        }
    }

    [Test]
    public async Task SigningOutOfTheAccountToo_SendsTheBrowserToEndItsSession()
    {
        using var app = App();

        await app.SignInAsync();
        await app.SignOutAsync(endAccountSession: true);

        var address = account.Shown[^1];
        var query = HttpUtility.ParseQueryString(address.Query);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(address.AbsoluteUri, Does.StartWith(FakeAccount.Authority + "connect/logout?"));
            Assert.That(query["client_id"], Is.EqualTo(FakeAccount.ClientId));
            Assert.That(query["post_logout_redirect_uri"], Is.EqualTo(FakeAccount.PostLogoutRedirectUri));
            Assert.That(query["id_token_hint"], Is.Not.Null.And.Not.Empty);
            Assert.That(store.Value, Is.Null);
        }
    }

    // ----- the bearer handler -----

    private sealed class Api(Func<HttpRequestMessage, HttpStatusCode> answer) : HttpMessageHandler
    {
        public List<(string? Token, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.Headers.Authorization?.Parameter, request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken)));

            return new HttpResponseMessage(answer(request));
        }
    }

    [Test]
    public async Task TheHandler_SendsTheToken()
    {
        using var app = App();

        await app.SignInAsync();

        using var api = new Api(_ => HttpStatusCode.OK);
        using var client = new HttpClient(new NuvToolsAccountNativeBearerHandler(app) { InnerHandler = api });

        using var response = await client.GetAsync(new Uri("https://api.product.test/things"));

        Assert.That(api.Requests.Single().Token, Is.EqualTo(await app.GetAccessTokenAsync()));
    }

    [Test]
    public async Task TheHandler_RenewsOnceWhenTheApiRefusesTheToken_AndSendsTheSameRequestAgain()
    {
        using var app = App();

        await app.SignInAsync();

        var refusals = 0;

        using var api = new Api(_ => refusals++ == 0 ? HttpStatusCode.Unauthorized : HttpStatusCode.OK);
        using var client = new HttpClient(new NuvToolsAccountNativeBearerHandler(app) { InnerHandler = api });
        using var content = new StringContent("""{"name":"Billing"}""");

        using var response = await client.PostAsync(new Uri("https://api.product.test/things"), content);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(api.Requests, Has.Count.EqualTo(2));
            Assert.That(api.Requests[1].Token, Is.Not.EqualTo(api.Requests[0].Token));
            Assert.That(api.Requests[1].Body, Is.EqualTo("""{"name":"Billing"}"""));
        }
    }

    [Test]
    public async Task TheHandler_DoesNotLoopWhenTheApiKeepsRefusing()
    {
        using var app = App();

        await app.SignInAsync();

        using var api = new Api(_ => HttpStatusCode.Unauthorized);
        using var client = new HttpClient(new NuvToolsAccountNativeBearerHandler(app) { InnerHandler = api });

        using var response = await client.GetAsync(new Uri("https://api.product.test/things"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(api.Requests, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task TheHandler_SendsNoTokenWhenNobodyIsSignedIn()
    {
        using var app = App();
        using var api = new Api(_ => HttpStatusCode.Unauthorized);
        using var client = new HttpClient(new NuvToolsAccountNativeBearerHandler(app) { InnerHandler = api });

        using var response = await client.GetAsync(new Uri("https://api.product.test/things"));

        Assert.That(api.Requests.Single().Token, Is.Null);
    }
}
