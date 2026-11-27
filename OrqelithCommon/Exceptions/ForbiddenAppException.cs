namespace OrqelithCommon.Exceptions;

public sealed class ForbiddenAppException(string message) : AppException(message, 403)
{
}
