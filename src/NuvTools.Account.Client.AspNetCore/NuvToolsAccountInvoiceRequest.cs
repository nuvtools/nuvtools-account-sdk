namespace NuvTools.Account.Client.AspNetCore;

/// <summary>An invoice the product issues for what it measured; the Account has Stripe charge the account's card.</summary>
/// <param name="Reference">
/// The product's own key for it. The same key answers the invoice already issued, so a request repeated
/// after a timeout never charges twice.
/// </param>
/// <param name="CurrencyCode">ISO 4217.</param>
/// <param name="Lines">What it charges for.</param>
/// <param name="PeriodStartUtc">The start of the period it bills.</param>
/// <param name="PeriodEndUtc">The end of that period.</param>
/// <param name="Description">A memo printed on it.</param>
/// <param name="PaymentMethodId">
/// The billing account's card the person chose for the product (from
/// <see cref="INuvToolsAccountPayments.ListPaymentMethodsAsync"/>); the account's default card when null,
/// and also when that card is no longer saved.
/// </param>
public record NuvToolsAccountInvoiceRequest(
    string Reference,
    string CurrencyCode,
    IReadOnlyList<NuvToolsAccountInvoiceLine> Lines,
    DateTimeOffset? PeriodStartUtc = null,
    DateTimeOffset? PeriodEndUtc = null,
    string? Description = null,
    string? PaymentMethodId = null);
