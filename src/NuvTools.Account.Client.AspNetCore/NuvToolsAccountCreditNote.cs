namespace NuvTools.Account.Client.AspNetCore;

/// <summary>A credit note on one of the product's invoices.</summary>
/// <param name="CreditNoteId">Its id at the Account.</param>
/// <param name="InvoiceId">The invoice it credits.</param>
/// <param name="Reference">The product's own key for it; null when it was raised at Stripe.</param>
/// <param name="Number">The number printed on it.</param>
/// <param name="CurrencyCode">ISO 4217.</param>
/// <param name="AmountMinor">How much it gave back, in minor units.</param>
/// <param name="IsVoid">Whether it was voided.</param>
/// <param name="CreatedOnUtc">When it was issued.</param>
public record NuvToolsAccountCreditNote(
    Guid CreditNoteId,
    Guid InvoiceId,
    string? Reference,
    string? Number,
    string CurrencyCode,
    long AmountMinor,
    bool IsVoid,
    DateTimeOffset CreatedOnUtc);
