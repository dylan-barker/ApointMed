using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Domain.Enums;
using ApointMed.Api.Features.Privacy.Shared;
using ApointMed.Api.Infrastructure.Auditing;
using ApointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ApointMed.Api.Features.Privacy.ResolvePrivacyRequest;

public sealed class ResolvePrivacyRequestHandler
    : IRequestHandler<ResolvePrivacyRequestRequest, Result<AdminPrivacyRequestResponse>>
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _timeProvider;
    private readonly AuditTrail _auditTrail;

    public ResolvePrivacyRequestHandler(
        AppDbContext db,
        TimeProvider timeProvider,
        AuditTrail auditTrail)
    {
        _db = db;
        _timeProvider = timeProvider;
        _auditTrail = auditTrail;
    }

    public async Task<Result<AdminPrivacyRequestResponse>> HandleAsync(
        ResolvePrivacyRequestRequest request,
        CancellationToken cancellationToken)
    {
        var privacyRequest = await _db.PrivacyRequests
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (privacyRequest is null)
        {
            return Result<AdminPrivacyRequestResponse>.Failure(
                Error.NotFound("privacy_request_not_found", "Privacy request was not found."));
        }

        if (privacyRequest.Status != PrivacyRequestStatus.Received)
        {
            return Result<AdminPrivacyRequestResponse>.Failure(
                Error.Conflict("privacy_request_already_resolved", "This request has already been resolved."));
        }

        privacyRequest.Status = request.Status;
        privacyRequest.Resolution = string.IsNullOrWhiteSpace(request.Resolution)
            ? null
            : request.Resolution.Trim();
        privacyRequest.ResolvedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        _auditTrail.Record(
            "privacy_request_resolved",
            nameof(ApointMed.Api.Domain.Entities.PrivacyRequest),
            privacyRequest.Id.ToString(),
            newValues: new { status = privacyRequest.Status.ToString() });
        await _db.SaveChangesAsync(cancellationToken);

        return Result<AdminPrivacyRequestResponse>.Success(
            PrivacyResponseFactory.ToAdminResponse(privacyRequest, privacyRequest.User));
    }
}
