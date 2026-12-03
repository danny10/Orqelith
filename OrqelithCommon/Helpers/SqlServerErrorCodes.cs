namespace OrqelithCommon.Helpers;

/// <summary>Classifies SQL Server error numbers without coupling to a provider or executing queries.</summary>
public static class SqlServerErrorCodes
{
    public static bool IsUniqueViolation(int number) => number is 2601 or 2627;
    public static bool IsConstraintViolation(int number) => number == 547;
    public static bool IsDeadlock(int number) => number == 1205;
}
