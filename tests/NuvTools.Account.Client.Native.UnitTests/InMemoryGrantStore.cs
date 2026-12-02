namespace NuvTools.Account.Client.Native.UnitTests;

/// <summary>The device's protected storage, for a test: what was written survives a new sign-in object, as it survives a restart.</summary>
internal sealed class InMemoryGrantStore : IAccountGrantStore
{
    public string? Value { get; set; }

    public Task<string?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Value);

    public Task WriteAsync(string value, CancellationToken cancellationToken)
    {
        Value = value;

        return Task.CompletedTask;
    }

    public Task ClearAsync(CancellationToken cancellationToken)
    {
        Value = null;

        return Task.CompletedTask;
    }
}
