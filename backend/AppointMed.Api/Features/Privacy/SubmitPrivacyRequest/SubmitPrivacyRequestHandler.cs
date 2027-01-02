using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Features.Privacy.Shared;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AppointMed.Api.Features.Privacy.SubmitPrivacyRequest;

public sealed class SubmitPrivacyRequestHandler
    : IRequestHandler<SubmitPrivacyRequestRequest, Result<PrivacyRequestResponse>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly AuditTrail _auditTrail;

    public SubmitPrivacyRequestHandler(
        AppDbContext db,
        ICurrentUser currentUser,
        AuditTrail auditTrail)
    {
        _db = db;
        _currentUser = currentUser;
        _auditTrail = auditTrail;
    }

    public async Task<Result<PrivacyRequestResponse>> HandleAsync(
        SubmitPrivacyRequestRequest request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<PrivacyRequestResponse>.Failure(
                Error.Unauthorized(OwnershipChecks.UnauthorizedCode, "Authentication is required."));
        }

        var userId = _currentUser.UserId.Value;
        var hasOpenRequest = await _db.PrivacyRequests.AnyAsync(
            candidate =>
                candidate.UserId == userId &&
                candidate.Type == request.Type &&
                candidate.Status == PrivacyRequestStatus.Received,
            cancellationToken);
        if (hasOpenRequest)
        {
            return Result<PrivacyRequestResponse>.Failure(AlreadyOpenError());
        }

        var privacyRequest = new PrivacyRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = request.Type,
        };
        _db.PrivacyRequests.Add(privacyRequest);
        _auditTrail.Record(
            "privacy_request_submitted",
            nameof(PrivacyRequest),
            privacyRequest.Id.ToString(),
            newValues: new { type = privacyRequest.Type.ToString() });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
            })
        {
            return Result<PrivacyRequestResponse>.Failure(AlreadyOpenError());
        }

        return Result<PrivacyRequestResponse>.Success(
            PrivacyResponseFactory.ToResponse(privacyRequest));
    }

    private static Error AlreadyOpenError() =>
        Error.Conflict(
            "privacy_request_already_open",
            "An open request of this type already exists.");
}
