using System.Linq;
using OrqelithCommon.Dto;

namespace OrqelithCommon.Helpers;

public static class OrderedQueryPage
{
    // Pure query composition: repositories own filters, stable ordering, SQL execution and cancellation.
    public static IQueryable<T> SelectPage<T>(IOrderedQueryable<T> query, int page, int size)
    {
        PageBounds.Validate(page, size);
        return query.Skip((page - 1) * size).Take(size);
    }
}
