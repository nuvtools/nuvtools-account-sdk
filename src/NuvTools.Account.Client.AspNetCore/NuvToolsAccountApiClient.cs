using Microsoft.Extensions.Logging;
using NuvTools.Common.ResultWrapper;

namespace NuvTools.Account.Client.AspNetCore;

/// <inheritdoc cref="INuvToolsAccountApi" />
/// <remarks>The product's token is added by <see cref="NuvToolsAccountApiTokenHandler"/>, on the client this one is built with.</remarks>
public class NuvToolsAccountApiClient(
    HttpClient httpClient,
    NuvToolsAccountApiOptions options,
    ILogger<NuvToolsAccountApiClient> logger) : INuvToolsAccountApi
{
    /// <summary>The header naming the person a product acts for.</summary>
    public const string ActingPersonHeader = NuvToolsAccountRequests.ActingPersonHeader;

    private const string Base = "api/v1/products/me";

    private const string Organizations = "api/v1/products/organizations";

    public Task<IResult<NuvToolsAccountAccess>> GetAccessAsync(Guid personId, Guid? organizationId, CancellationToken cancellationToken = default)
        => SendAsync<NuvToolsAccountAccess>(HttpMethod.Get,
            $"{Base}/access?personId={personId}" + (organizationId is { } organization ? $"&organizationId={organization}" : string.Empty),
            null, null, cancellationToken);

    public Task<IResult<NuvToolsAccountEnrollment>> GetEnrollmentAsync(Guid? organizationId, Guid? personId, CancellationToken cancellationToken = default)
        => SendAsync<NuvToolsAccountEnrollment>(HttpMethod.Get,
            organizationId is { } organization ? $"{Base}/enrollments/owner?organizationId={organization}" : $"{Base}/enrollments/owner?personId={personId}",
            null, null, cancellationToken);

    public Task<IResult<NuvToolsAccountEnrollment>> EnrollAsync(Guid actingPersonId, Guid? organizationId, Guid? personId, CancellationToken cancellationToken = default)
        => SendAsync<NuvToolsAccountEnrollment>(HttpMethod.Post, $"{Base}/enrollments", new { organizationId, personId }, actingPersonId, cancellationToken);

    public Task<IResult<NuvToolsAccountStanding>> GetStandingAsync(Guid enrollmentId, CancellationToken cancellationToken = default)
        => SendAsync<NuvToolsAccountStanding>(HttpMethod.Get, $"{Base}/enrollments/{enrollmentId}/standing", null, null, cancellationToken);

    public Task<IResult<NuvToolsAccountEnrollment>> SetEnrollmentStatusAsync(
        Guid actingPersonId, Guid enrollmentId, NuvToolsAccountEnrollmentStatus status, CancellationToken cancellationToken = default)
        => SendAsync<NuvToolsAccountEnrollment>(HttpMethod.Patch, $"{Base}/enrollments/{enrollmentId}", new { status }, actingPersonId, cancellationToken);

    public async Task<IResult> EndEnrollmentAsync(Guid actingPersonId, Guid enrollmentId, CancellationToken cancellationToken = default)
        => await SendAsync<object>(HttpMethod.Delete, $"{Base}/enrollments/{enrollmentId}", null, actingPersonId, cancellationToken, allowEmptyData: true);

    public async Task<IResult> PublishLicenseTypesAsync(IReadOnlyList<NuvToolsAccountLicenseType> licenseTypes, CancellationToken cancellationToken = default)
        => await SendAsync<object>(HttpMethod.Put, $"{Base}/license-types", licenseTypes, null, cancellationToken);

    public Task<IResult<IReadOnlyList<NuvToolsAccountEnrollmentPerson>>> GetPeopleAsync(Guid enrollmentId, CancellationToken cancellationToken = default)
        => SendAsync<IReadOnlyList<NuvToolsAccountEnrollmentPerson>>(HttpMethod.Get, $"{Base}/enrollments/{enrollmentId}/people", null, null, cancellationToken);

    public Task<IResult<NuvToolsAccountEnrollmentPerson>> SetLicenseAsync(
        Guid actingPersonId, Guid enrollmentId, Guid personId, string? licenseType, CancellationToken cancellationToken = default)
        => licenseType is null
            ? SendAsync<NuvToolsAccountEnrollmentPerson>(HttpMethod.Delete, $"{Base}/enrollments/{enrollmentId}/people/{personId}/license", null, actingPersonId, cancellationToken)
            : SendAsync<NuvToolsAccountEnrollmentPerson>(HttpMethod.Put, $"{Base}/enrollments/{enrollmentId}/people/{personId}/license", new { licenseType }, actingPersonId, cancellationToken);

    public Task<IResult<NuvToolsAccountOrganizationIdentity>> GetOrganizationIdentityAsync(Guid organizationId, CancellationToken cancellationToken = default)
        => SendAsync<NuvToolsAccountOrganizationIdentity>(HttpMethod.Get, $"{Organizations}/{organizationId}/identity", null, null, cancellationToken);

    public Task<IResult<NuvToolsAccountOrganizationImageContent>> GetOrganizationImageAsync(Guid organizationId, string slot, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slot);

        return _requests.ReadImageAsync($"{Organizations}/{organizationId}/identity/images/{Uri.EscapeDataString(slot)}", cancellationToken);
    }

    private readonly NuvToolsAccountRequests _requests = new(httpClient, options, logger);

    private Task<IResult<T>> SendAsync<T>(
        HttpMethod method, string path, object? body, Guid? actingPersonId, CancellationToken cancellationToken, bool allowEmptyData = false)
        => _requests.SendAsync<T>(method, path, body, actingPersonId, cancellationToken, allowEmptyData);
}
