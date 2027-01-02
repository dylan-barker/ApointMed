using System.Text.Json;
using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Middleware;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Infrastructure.Persistence;

namespace AppointMed.Api.Infrastructure.Auditing;

/// <summary>
/// Queues audit log entries in the current DbContext so they commit with the change being audited.
/// </summary>
public sealed class AuditTrail
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditTrail(AppDbContext db, ICurrentUser currentUser, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _currentUser = currentUser;
        _httpContextAccessor = httpContextAccessor;
    }

    public void Record(
        string action,
        string entityName,
        string entityId,
        object? oldValues = null,
        object? newValues = null)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var userId = _currentUser.UserId;

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            OldValues = Serialize(oldValues),
            NewValues = Serialize(newValues),
            CorrelationId = httpContext is null ? null : CorrelationIdMiddleware.GetCorrelationId(httpContext),
            IpAddress = httpContext?.Connection.RemoteIpAddress?.ToString(),
        });
    }

    private static string? Serialize(object? value) =>
        value is null ? null : JsonSerializer.Serialize(value, SerializerOptions);
}
