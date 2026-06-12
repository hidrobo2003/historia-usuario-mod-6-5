namespace Firmeza.Api.Infrastructure;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "Firmeza.Api";
    public string Audience { get; set; } = "Firmeza.Clients";
    public string SigningKey { get; set; } = "CHANGE_ME_TO_A_LONG_RANDOM_SECRET_KEY_32_CHARS_MINIMUM";
    public int ExpirationMinutes { get; set; } = 120;
}
