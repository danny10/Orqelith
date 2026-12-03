using System;
using System.Text.Json.Serialization;

namespace OrqelithCommon.Dto;

public sealed class ApiResponseDto<T> : IResourceResponseEnvelope
{
    public bool Success
    {
        get; set;
    }
    public string Message { get; set; } = string.Empty;
    public T? Data
    {
        get; set;
    }

    bool IResourceResponseEnvelope.TryGetResourceId(out Guid id)
    {
        id = Success && Data is IResourceResponse resource ? resource.Id : Guid.Empty;
        return id != Guid.Empty;
    }

    [JsonConstructor]
    public ApiResponseDto()
    {
    }

    public static ApiResponseDto<T> Ok(T data, string message = "Operación exitosa") =>
        new()
        {
            Success = true,
            Message = message,
            Data = data
        };
}
