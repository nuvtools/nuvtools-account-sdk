namespace NuvTools.Account.Client.AspNetCore;

/// <summary>
/// What the Account posts to the product's events endpoint when something the product issued changed:
/// the kind of thing and its id. Nothing else, by design — the product reads it back, so a message that
/// arrives late or twice is harmless.
/// </summary>
/// <param name="EventId">The message's id; the same on every retry of it.</param>
/// <param name="Kind">See <see cref="NuvToolsAccountEventKinds"/>.</param>
/// <param name="Id">The id of what changed, at the Account.</param>
/// <param name="OccurredOnUtc">When the change was recorded.</param>
public record NuvToolsAccountEvent(Guid EventId, string Kind, Guid Id, DateTimeOffset OccurredOnUtc);
