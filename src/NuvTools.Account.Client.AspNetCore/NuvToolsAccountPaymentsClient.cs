using Microsoft.Extensions.Logging;
using NuvTools.Common.ResultWrapper;

namespace NuvTools.Account.Client.AspNetCore;

/// <inheritdoc cref="INuvToolsAccountPayments" />
/// <remarks>The product's token is added by <see cref="NuvToolsAccountApiTokenHandler"/>, on the client this one is built with.</remarks>
public class NuvToolsAccountPaymentsClient(
    HttpClient httpClient,
    NuvToolsAccountApiOptions options,
    ILogger<NuvToolsAccountPaymentsClient> logger) : INuvToolsAccountPayments
{
    private const string Base = "api/v1/products";

    private readonly NuvToolsAccountRequests _requests = new(httpClient, options, logger);

    public Task<IResult<NuvToolsAccountPaymentMethod>> GetPaymentMethodAsync(Guid billingAccountId, CancellationToken cancellationToken = default)
        => _requests.SendAsync<NuvToolsAccountPaymentMethod>(HttpMethod.Get, $"{Base}/billing-accounts/{billingAccountId}/payment-method", null, null, cancellationToken);

    public Task<IResult<IReadOnlyList<NuvToolsAccountPaymentMethod>>> ListPaymentMethodsAsync(Guid billingAccountId, CancellationToken cancellationToken = default)
        => _requests.SendAsync<IReadOnlyList<NuvToolsAccountPaymentMethod>>(HttpMethod.Get, $"{Base}/billing-accounts/{billingAccountId}/payment-methods", null, null, cancellationToken);

    public Task<IResult<NuvToolsAccountInvoice>> IssueInvoiceAsync(Guid billingAccountId, NuvToolsAccountInvoiceRequest request, CancellationToken cancellationToken = default)
        => _requests.SendAsync<NuvToolsAccountInvoice>(HttpMethod.Post, $"{Base}/billing-accounts/{billingAccountId}/invoices", request, null, cancellationToken);

    public Task<IResult<NuvToolsAccountInvoice>> GetInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default)
        => _requests.SendAsync<NuvToolsAccountInvoice>(HttpMethod.Get, $"{Base}/invoices/{invoiceId}", null, null, cancellationToken);

    public Task<IResult<NuvToolsAccountCreditNote>> IssueCreditNoteAsync(Guid invoiceId, NuvToolsAccountCreditNoteRequest request, CancellationToken cancellationToken = default)
        => _requests.SendAsync<NuvToolsAccountCreditNote>(HttpMethod.Post, $"{Base}/invoices/{invoiceId}/credit-notes", request, null, cancellationToken);

    public Task<IResult<NuvToolsAccountCreditNote>> GetCreditNoteAsync(Guid creditNoteId, CancellationToken cancellationToken = default)
        => _requests.SendAsync<NuvToolsAccountCreditNote>(HttpMethod.Get, $"{Base}/credit-notes/{creditNoteId}", null, null, cancellationToken);

    public Task<IResult<NuvToolsAccountTransfer>> SendTransferAsync(Guid payoutAccountId, NuvToolsAccountTransferRequest request, CancellationToken cancellationToken = default)
        => _requests.SendAsync<NuvToolsAccountTransfer>(HttpMethod.Post, $"{Base}/payout-accounts/{payoutAccountId}/transfers", request, null, cancellationToken);

    public Task<IResult<NuvToolsAccountTransfer>> GetTransferAsync(Guid transferId, CancellationToken cancellationToken = default)
        => _requests.SendAsync<NuvToolsAccountTransfer>(HttpMethod.Get, $"{Base}/transfers/{transferId}", null, null, cancellationToken);
}
