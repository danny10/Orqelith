using System;

namespace OrqelithCommon.Security;

/// <summary>Approved security lifetimes shared by JWT and persisted sessions.</summary>
public static class SessionPolicy
{
    public const int AccessTokenMaxMinutes = 15;
    public const int IdleMinutes = 30;
    public const int AbsoluteHours = 8;
    public static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(IdleMinutes);
    public static readonly TimeSpan AbsoluteLimit = TimeSpan.FromHours(AbsoluteHours);

    public static bool IsWithinLifetime(DateTimeOffset? started, DateTimeOffset? lastActivity,
        DateTimeOffset expires, DateTimeOffset now) =>
        started.HasValue && lastActivity.HasValue &&
        started.Value <= now && started.Value > now - AbsoluteLimit &&
        lastActivity.Value <= now && lastActivity.Value > now - IdleLimit && expires > now;
}
