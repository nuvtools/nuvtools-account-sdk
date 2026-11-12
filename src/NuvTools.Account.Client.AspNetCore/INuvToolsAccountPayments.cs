using NuvTools.Common.ResultWrapper;

namespace NuvTools.Account.Client.AspNetCore;

/// <summary>
/// How a product takes and moves money — only through the Account, which alone holds a Stripe key: the
/// card a billing account is charged to, invoices for what the product measured, credit notes, and
/// transfers to payout accounts.
/// </summary>
/// <remarks>
/// <para>
/// Every write carries the product's own reference, which makes a repeated request answer what the first
/// one did instead of charging, refunding or paying twice. The product reads back only what it issued.
/// </para>
/// <para>
/// What happens afterwards reaches the product as a <see cref="NuvToolsAccountEvent"/> at its events
/// endpoint; it reads the object back here.
/// </para>
/// </remarks>
public interface INuvToolsAccountPayments
{
    /// <summary>The card the billing account's invoices are charged to; not found when it has none.</summary>
    Task<IResult<NuvToolsAccountPaymentMethod>> GetPaymentMethodAsync(Guid billingAccountId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every card saved on the billing account, the default one marked, so a person can choose which one pays
    /// for the product. Cards are added and removed only in the Account's portal.
    /// </summary>
    Task<IResult<IReadOnlyList<NuvToolsAccountPaymentMethod>>> ListPaymentMethodsAsync(Guid billingAccountId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Invoices the billing account, and has Stripe charge the card the request names — the account's default
    /// card when it names none, or one no longer saved.
    /// </summary>
    Task<IResult<NuvToolsAccountInvoice>> IssueInvoiceAsync(Guid billingAccountId, NuvToolsAccountInvoiceRequest request, CancellationToken cancellationToken = default);

    /// <summary>One of the product's invoices, as it stands.</summary>
    Task<IResult<NuvToolsAccountInvoice>> GetInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default);

    /// <summary>Gives back part or all of a paid invoice, refunded to the card.</summary>
    Task<IResult<NuvToolsAccountCreditNote>> IssueCreditNoteAsync(Guid invoiceId, NuvToolsAccountCreditNoteRequest request, CancellationToken cancellationToken = default);

    /// <summary>A credit note on one of the product's invoices.</summary>
    Task<IResult<NuvToolsAccountCreditNote>> GetCreditNoteAsync(Guid creditNoteId, CancellationToken cancellationToken = default);

    /// <summary>Pays a payout account, funded by one of the product's paid invoices when named.</summary>
    Task<IResult<NuvToolsAccountTransfer>> SendTransferAsync(Guid payoutAccountId, NuvToolsAccountTransferRequest request, CancellationToken cancellationToken = default);

    /// <summary>A transfer the product sent.</summary>
    Task<IResult<NuvToolsAccountTransfer>> GetTransferAsync(Guid transferId, CancellationToken cancellationToken = default);
}
