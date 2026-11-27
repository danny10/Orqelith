namespace OrqelithAuth.Modules.Auth.Dto;

public sealed class RefreshTokenDto
{
    // Browser requests obtain the credential from the HttpOnly cookie.
    public string? RefreshToken { get; set; } = string.Empty;

    // Exclusively populated by AuthController from validated browser headers/cookies.
    [System.Text.Json.Serialization.JsonIgnore]
    public BrowserRefreshAttempt? BrowserAttempt
    {
        get; set;
    }
}

// Not a DTO accepted from JSON. Keep the proof out of ToString/logs.
public sealed class BrowserRefreshAttempt(string handle, string nonce, string proof)
{
    public string Handle { get; } = handle;
    public string Nonce { get; } = nonce;
    public string Proof { get; } = proof;
}
