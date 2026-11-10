namespace NuvTools.Account.Client.AspNetCore;

/// <summary>Where an invoice stands; the values travel as numbers.</summary>
public enum NuvToolsAccountInvoiceStatus
{
    /// <summary>Still being written; nobody owes it yet.</summary>
    Draft = 1,

    /// <summary>Issued and not paid: its charge is on its way, or was refused.</summary>
    Open = 2,

    Paid = 3,

    /// <summary>Cancelled after it was issued; nobody owes it.</summary>
    Void = 4,

    /// <summary>Still owed, but no longer collected.</summary>
    Uncollectible = 5
}
