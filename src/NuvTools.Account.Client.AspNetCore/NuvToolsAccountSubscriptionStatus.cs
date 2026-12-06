namespace NuvTools.Account.Client.AspNetCore;

/// <summary>A subscription's state, as the payment provider reports it; the Account's own values.</summary>
public enum NuvToolsAccountSubscriptionStatus
{
    /// <summary>Checkout finished but the first payment has not settled.</summary>
    Incomplete = 1,

    /// <summary>The first payment never settled; the subscription will not start.</summary>
    IncompleteExpired = 2,

    Trialing = 3,

    Active = 4,

    /// <summary>A renewal failed and is being retried. Still entitled while it is.</summary>
    PastDue = 5,

    Canceled = 6,

    /// <summary>The retries of a failed renewal stopped.</summary>
    Unpaid = 7,

    Paused = 8
}
