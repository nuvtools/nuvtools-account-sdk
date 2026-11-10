namespace NuvTools.Account.Client.AspNetCore;

/// <summary>The card a billing account's invoices are charged to — never its number.</summary>
public record NuvToolsAccountPaymentMethod(
    string PaymentMethodId,
    string? Brand,
    string? Last4,
    int? ExpiryMonth,
    int? ExpiryYear,
    bool IsDefault);
