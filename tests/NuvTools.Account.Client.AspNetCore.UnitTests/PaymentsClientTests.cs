using Microsoft.Extensions.Logging.Abstractions;

namespace NuvTools.Account.Client.AspNetCore.UnitTests;

/// <summary>The payments client as a product uses it: the cards it reads, and the card an invoice names.</summary>
[TestFixture]
public class PaymentsClientTests
{
    private static readonly Guid BillingAccount = Guid.Parse("0199f5d2-0000-7000-8000-0000000000d1");

    private StubAccount account = null!;

    [SetUp]
    public void CreateAccount() => account = new StubAccount();

    [TearDown]
    public void Dispose() => account.Dispose();

    private NuvToolsAccountPaymentsClient Client() =>
        new(new HttpClient(account, disposeHandler: false) { BaseAddress = new Uri("https://account.nuvtools.test/") },
            new NuvToolsAccountApiOptions { BaseUrl = "https://account.nuvtools.test" },
            NullLogger<NuvToolsAccountPaymentsClient>.Instance);

    [Test]
    public async Task TheCards_AreReadFromTheAccountsList_WithTheDefaultMarked()
    {
        account.Body = """
            {"succeeded":true,"data":[
              {"paymentMethodId":"pm_1","brand":"visa","last4":"4242","expiryMonth":12,"expiryYear":2034,"isDefault":true},
              {"paymentMethodId":"pm_2","brand":"mastercard","last4":"4444","expiryMonth":3,"expiryYear":2030,"isDefault":false}]}
            """;

        var cards = await Client().ListPaymentMethodsAsync(BillingAccount);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cards.Succeeded, Is.True);
            Assert.That(cards.Data!.Select(e => e.PaymentMethodId), Is.EqualTo(new[] { "pm_1", "pm_2" }));
            Assert.That(cards.Data!.Single(e => e.IsDefault).Last4, Is.EqualTo("4242"));
            Assert.That(account.Requests.Single().PathAndQuery, Is.EqualTo($"/api/v1/products/billing-accounts/{BillingAccount}/payment-methods"));
        }
    }

    [Test]
    public async Task AnInvoice_CarriesTheCardChosenForTheProduct()
    {
        await Client().IssueInvoiceAsync(BillingAccount,
            new NuvToolsAccountInvoiceRequest("invoice:1", "BRL", [new NuvToolsAccountInvoiceLine("Geography API", 1500)], PaymentMethodId: "pm_2"));

        Assert.That(account.Requests.Single().Body, Does.Contain("\"paymentMethodId\":\"pm_2\""));
    }
}
