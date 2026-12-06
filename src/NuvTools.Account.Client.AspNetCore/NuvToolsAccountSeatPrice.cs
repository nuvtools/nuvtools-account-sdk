namespace NuvTools.Account.Client.AspNetCore;

/// <summary>What one seat of a billed licence costs, as the Account's catalogue has it now.</summary>
/// <param name="LicenseTypeCode">The licence the seat is of.</param>
/// <param name="AmountMinor">The price of one seat, in the currency's minor units.</param>
/// <param name="CurrencyCode">Its currency.</param>
/// <param name="Interval">How often it is charged: <c>month</c>, <c>year</c>.</param>
public record NuvToolsAccountSeatPrice(string LicenseTypeCode, long AmountMinor, string CurrencyCode, string? Interval);
