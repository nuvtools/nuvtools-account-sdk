namespace NuvTools.Account.Client.AspNetCore;

/// <summary>The kinds of <see cref="NuvToolsAccountEvent"/>, and where each is read back.</summary>
public static class NuvToolsAccountEventKinds
{
    /// <summary>One of the product's invoices — paid, refused, voided. <see cref="INuvToolsAccountPayments.GetInvoiceAsync"/>.</summary>
    public const string Invoice = "invoice";

    /// <summary>A credit note on one of its invoices. <see cref="INuvToolsAccountPayments.GetCreditNoteAsync"/>.</summary>
    public const string CreditNote = "credit-note";

    /// <summary>A payout account — whether it can be paid. Read with the product's payout account route.</summary>
    public const string PayoutAccount = "payout-account";
}
