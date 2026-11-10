namespace NuvTools.Account.Client.AspNetCore;

/// <summary>An invoice the product issued, as it stands at the Account.</summary>
/// <param name="InvoiceId">Its id at the Account; what the product keeps.</param>
/// <param name="BillingAccountId">Who owes it.</param>
/// <param name="Reference">The product's own key for it.</param>
/// <param name="Number">The number printed on it.</param>
/// <param name="Status">Where it stands.</param>
/// <param name="CurrencyCode">ISO 4217.</param>
/// <param name="TotalMinor">What it charges.</param>
/// <param name="AmountPaidMinor">What was paid of it.</param>
/// <param name="AmountDueMinor">What is still owed.</param>
/// <param name="PaidOnUtc">When it was paid.</param>
/// <param name="FailureReason">Why its last charge was refused, while it is still owed.</param>
/// <param name="CanFundTransfers">Whether it was charged, so a transfer can name it as its source.</param>
/// <param name="CreditedMinor">How much of it was given back by credit notes that stand.</param>
public record NuvToolsAccountInvoice(
    Guid InvoiceId,
    Guid BillingAccountId,
    string Reference,
    string? Number,
    NuvToolsAccountInvoiceStatus Status,
    string CurrencyCode,
    long TotalMinor,
    long AmountPaidMinor,
    long AmountDueMinor,
    DateTimeOffset? PaidOnUtc,
    string? FailureReason,
    bool CanFundTransfers,
    long CreditedMinor);
