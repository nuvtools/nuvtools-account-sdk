namespace NuvTools.Account.Client.AspNetCore;

/// <summary>Money the product sent to a payout account.</summary>
public record NuvToolsAccountTransfer(
    Guid TransferId,
    Guid PayoutAccountId,
    string Reference,
    Guid? SourceInvoiceId,
    string CurrencyCode,
    long AmountMinor,
    DateTimeOffset CreatedOnUtc);
