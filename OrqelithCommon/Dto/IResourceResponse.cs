using System;

namespace OrqelithCommon.Dto;

public interface IResourceResponse
{
    Guid Id
    {
        get;
    }
}

public interface IResourceResponseEnvelope
{
    bool TryGetResourceId(out Guid id);
}
