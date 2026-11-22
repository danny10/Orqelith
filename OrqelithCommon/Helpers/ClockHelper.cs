using System;

namespace OrqelithCommon.Helpers;

public static class ClockHelper
{
    public static DateTimeOffset NowUtc() => DateTimeOffset.UtcNow;
}
