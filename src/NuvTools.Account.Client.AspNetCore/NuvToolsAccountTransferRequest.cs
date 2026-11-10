namespace NuvTools.Account.Client.AspNetCore;

/// <summary>A payment the product makes to a payout account.</summary>
/// <param name="Reference">The product's own key for it; the same key answers the transfer already sent.</param>
/// <param name="AmountMinor">How much, in minor units.</param>
/// <param name="CurrencyCode">ISO 4217.</param>
/// <param name="SourceInvoiceId">One of the product's paid invoices whose charge funds it.</param>
public record NuvToolsAccountTransferRequest(string Reference, long AmountMinor, string CurrencyCode, Guid? SourceInvoiceId = null);
