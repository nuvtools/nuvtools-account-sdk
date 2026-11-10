namespace NuvTools.Account.Client.AspNetCore;

/// <summary>Part or all of a paid invoice given back to the card.</summary>
/// <param name="Reference">The product's own key for it; the same key answers the credit note already issued.</param>
/// <param name="AmountMinor">How much, in minor units; at most what is left of what was paid.</param>
/// <param name="Memo">Why, printed on it.</param>
public record NuvToolsAccountCreditNoteRequest(string Reference, long AmountMinor, string? Memo = null);
