using System;

namespace OrqelithAuth.Modules.EmailSecurity.Entities;

public sealed class PasswordRecoveryRequest
{
    public Guid Id
    {
        get; set;
    }
    public string ProtectedEmail { get; set; } = string.Empty;
    public DateTimeOffset CreatedUtc
    {
        get; set;
    }
    public DateTimeOffset ExpiresUtc
    {
        get; set;
    }
    // Next retry time or the end of an active lease.
    public DateTimeOffset AvailableUtc
    {
        get; set;
    }
    public int AttemptCount
    {
        get; set;
    }
    public Guid? LeaseId
    {
        get; set;
    }
}
