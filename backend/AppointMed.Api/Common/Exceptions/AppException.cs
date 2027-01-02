using System.Net;

namespace AppointMed.Api.Common.Exceptions;

public abstract class AppException : Exception
{
    protected AppException(string code, string message, HttpStatusCode statusCode)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
    }

    public string Code { get; }

    public HttpStatusCode StatusCode { get; }
}

public sealed class NotFoundException : AppException
{
    public NotFoundException(string code, string message)
        : base(code, message, HttpStatusCode.NotFound)
    {
    }
}

public sealed class ConflictException : AppException
{
    public ConflictException(string code, string message)
        : base(code, message, HttpStatusCode.Conflict)
    {
    }
}

public sealed class ForbiddenException : AppException
{
    public ForbiddenException(string code, string message)
        : base(code, message, HttpStatusCode.Forbidden)
    {
    }
}

public sealed class UnauthorizedException : AppException
{
    public UnauthorizedException(string code, string message)
        : base(code, message, HttpStatusCode.Unauthorized)
    {
    }
}

public sealed class BadRequestException : AppException
{
    public BadRequestException(string code, string message)
        : base(code, message, HttpStatusCode.BadRequest)
    {
    }
}
