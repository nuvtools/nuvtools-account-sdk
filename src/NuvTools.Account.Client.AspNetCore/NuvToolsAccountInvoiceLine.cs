namespace NuvTools.Account.Client.AspNetCore;

/// <summary>One line of an invoice the product issues: what it charges for, and the line's whole amount in minor units.</summary>
public record NuvToolsAccountInvoiceLine(string Description, long AmountMinor);
