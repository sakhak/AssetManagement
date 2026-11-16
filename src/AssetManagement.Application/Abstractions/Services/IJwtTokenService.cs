using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Services;

public class JwtTokenPair
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiration { get; set; }
}

public interface IJwtTokenService
{
    JwtTokenPair GenerateToken(User user);
}
