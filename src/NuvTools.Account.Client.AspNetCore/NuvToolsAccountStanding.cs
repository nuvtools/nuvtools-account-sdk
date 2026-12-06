namespace NuvTools.Account.Client.AspNetCore;

/// <summary>
/// Where an enrolment's owner stands with what the Account keeps for the product: the subscription that
/// pays for it, the card behind that subscription and the owner's registration. Read to tell the
/// product's own people what is still missing; all of it is changed only in the Account's portal.
/// </summary>
/// <param name="SubscriptionStatus">The subscription still being charged — active, in trial or past due; <see langword="null"/> when there is none.</param>
/// <param name="TrialEndsOnUtc">When the trial ends, while the subscription is in one.</param>
/// <param name="HasPaymentMethod">
/// Whether the billing account that pays has a card to charge. <see langword="null"/> when that could not
/// be read, or when nothing is charged: no subscription, or an internal plan.
/// </param>
/// <param name="RegistrationComplete">Whether the organization's registration has a tax id and an address; <see langword="false"/> for a person enrolled on their own.</param>
/// <param name="Lapsed">
/// Whether the owner had a subscription to the product and has none running now — a trial that ran out
/// with no card, a cancellation. The gate then refuses everybody of the enrolment until the owner
/// subscribes again; nothing was removed.
/// </param>
/// <param name="OwnerNames">The organization's owners, the people who can subscribe for it; the person's own name for one enrolled on their own.</param>
/// <param name="SeatPrices">
/// What each billed licence's seat costs on the plan the owner is on, was last on, or — when that one is
/// no longer sold — the plan a sign-up from the product starts. Empty when the catalogue has no price.
/// </param>
public record NuvToolsAccountStanding(
    NuvToolsAccountSubscriptionStatus? SubscriptionStatus,
    DateTimeOffset? TrialEndsOnUtc,
    bool? HasPaymentMethod,
    bool RegistrationComplete,
    bool Lapsed = false,
    IReadOnlyList<string>? OwnerNames = null,
    IReadOnlyList<NuvToolsAccountSeatPrice>? SeatPrices = null);
