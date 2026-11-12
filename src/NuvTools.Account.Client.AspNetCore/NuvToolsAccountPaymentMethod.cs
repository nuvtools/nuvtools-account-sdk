namespace NuvTools.Account.Client.AspNetCore;

/// <summary>A card saved on a billing account — never its number. <see cref="IsDefault"/> marks the account's default card.</summary>
public record NuvToolsAccountPaymentMethod(
    string PaymentMethodId,
    string? Brand,
    string? Last4,
    int? ExpiryMonth,
    int? ExpiryYear,
    bool IsDefault);
