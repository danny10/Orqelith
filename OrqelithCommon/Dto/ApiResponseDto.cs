using System.Text.Json.Serialization;

namespace OrqelithCommon.Dto;

public sealed class ApiResponseDto<T>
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
