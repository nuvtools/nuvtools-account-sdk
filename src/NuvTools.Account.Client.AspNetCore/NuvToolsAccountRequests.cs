using Microsoft.Extensions.Logging;
using NuvTools.Common.ResultWrapper;
using System.Net.Http.Json;

namespace NuvTools.Account.Client.AspNetCore;

/// <summary>
/// One request to the Account's product API, read into a result the way every client of this package
/// reads it: the Account's own refusals as they are, anything else as "not available".
/// </summary>
/// <remarks>
/// Unconfigured, every call fails without a request. A call the Account cannot answer fails with a result
/// that is not "not found", so a caller can tell "no" from "could not ask".
/// </remarks>
internal sealed class NuvToolsAccountRequests(HttpClient httpClient, NuvToolsAccountApiOptions options, ILogger logger)
{
    /// <summary>The header naming the person a product acts for.</summary>
    public const string ActingPersonHeader = "X-NuvTools-Acting-Person";

    public async Task<IResult<T>> SendAsync<T>(
        HttpMethod method, string path, object? body, Guid? actingPersonId, CancellationToken cancellationToken, bool allowEmptyData = false)
    {
        if (!options.IsConfigured) return NotAvailable<T>(path, "not configured");

        try
        {
            using var request = new HttpRequestMessage(method, path);

            if (body is not null) request.Content = JsonContent.Create(body);

            if (actingPersonId is { } acting) request.Headers.Add(ActingPersonHeader, acting.ToString());

            using var response = await httpClient.SendAsync(request, cancellationToken);

            // Every refusal of the Account comes in its own result wrapper, a "not found" included.
            var result = await response.ToResultAsync<T>(cancellationToken);

            if (result.Succeeded || result.ContainsNotFound || (int)response.StatusCode is >= 400 and < 500)
                return result.Succeeded && result.Data is null && !allowEmptyData
                    ? NotAvailable<T>(path, "an answer without data")
                    : result;

            return NotAvailable<T>(path, $"{(int)response.StatusCode} {response.ReasonPhrase}");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or InvalidOperationException
                                                     or System.Text.Json.JsonException)
        {
            return NotAvailable<T>(path, exception.Message);
        }
    }

    /// <summary>Reads an image the Account answers as a file; a 404 is "not found", anything else unexpected "not available".</summary>
    public async Task<IResult<NuvToolsAccountOrganizationImageContent>> ReadImageAsync(string path, CancellationToken cancellationToken)
    {
        if (!options.IsConfigured) return NotAvailable<NuvToolsAccountOrganizationImageContent>(path, "not configured");

        try
        {
            using var response = await httpClient.GetAsync(path, cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return Result<NuvToolsAccountOrganizationImageContent>.FailNotFound(NuvToolsAccountApiMessages.ImageNotFound);

            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType is not { } contentType)
                return NotAvailable<NuvToolsAccountOrganizationImageContent>(path, $"{(int)response.StatusCode} {response.ReasonPhrase}");

            return Result<NuvToolsAccountOrganizationImageContent>.Success(
                new NuvToolsAccountOrganizationImageContent(await response.Content.ReadAsByteArrayAsync(cancellationToken), contentType));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            return NotAvailable<NuvToolsAccountOrganizationImageContent>(path, exception.Message);
        }
    }

    private IResult<T> NotAvailable<T>(string path, string reason)
    {
        logger.LogWarning("Nuv Tools Account could not be asked {Path}: {Reason}.", path, reason);

        return Result<T>.Fail(NuvToolsAccountApiMessages.NotAvailable);
    }
}
