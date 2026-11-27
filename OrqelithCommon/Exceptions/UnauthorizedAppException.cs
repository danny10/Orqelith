namespace OrqelithCommon.Exceptions;

public sealed class UnauthorizedAppException : AppException
{
    public string? Code
    {
        get;
    }
    public UnauthorizedAppException(string message, string? code = null) : base(message, 401)
    {
        Code = code;
    }
}
