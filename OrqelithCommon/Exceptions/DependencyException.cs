namespace OrqelithCommon.Exceptions;

public sealed class DependencyException : AppException
{
    public DependencyException(string message) : base(message, 502) { }
}
