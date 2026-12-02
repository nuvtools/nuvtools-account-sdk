using System.Text;
using System.Text.Json;

namespace NuvTools.Account.Client.Native;

/// <summary>
/// Reads a JWT's payload without validating it. The application holds no key to validate with and
/// does not need to: the token came straight from the Account over TLS, in answer to its own
/// request. It only needs to know when the token expires and which context it is for. The API the
/// token is sent to is what validates it.
/// </summary>
internal static class TokenClaims
{
    /// <summary>Whether the token has expired, or is not a JWT whose expiry can be read.</summary>
    public static bool HasExpired(string token, DateTimeOffset now) =>
        !TryRead(token, out var payload)
        || !payload.TryGetProperty("exp", out var exp)
        || !exp.TryGetInt64(out var seconds)
        || DateTimeOffset.FromUnixTimeSeconds(seconds) <= now.AddSeconds(30);

    /// <summary>
    /// The organization the token was issued for, or null for the person's own context or a token
    /// that cannot be read.
    /// </summary>
    public static Guid? OrganizationOf(string token) =>
        TryRead(token, out var payload)
        && payload.TryGetProperty("ctx", out var context) && context.ValueEquals("organization")
        && payload.TryGetProperty("org", out var organization) && Guid.TryParse(organization.GetString(), out var organizationId)
            ? organizationId
            : null;

    private static bool TryRead(string token, out JsonElement payload)
    {
        payload = default;

        var parts = token.Split('.');

        if (parts.Length != 3) return false;

        try
        {
            var encoded = parts[1].Replace('-', '+').Replace('_', '/');

            encoded = encoded.PadRight(encoded.Length + (4 - encoded.Length % 4) % 4, '=');

            using var document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(encoded)));

            payload = document.RootElement.Clone();

            return payload.ValueKind == JsonValueKind.Object;
        }
        catch (Exception exception) when (exception is FormatException or JsonException)
        {
            return false;
        }
    }
}
