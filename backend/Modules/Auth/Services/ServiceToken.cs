using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;

namespace Auth.Services;

// Выпускает JWT-токены для вошедших пользователей.
public class ServiceToken
{
    private readonly IConfiguration _configuration;

    // Сохраняет конфигурацию, из которой берутся ключ и параметры токена.
    public ServiceToken(IConfiguration config)
    {
        _configuration = config;
    }

    // Собирает и подписывает JWT с идентификатором пользователя.
    public string GenerateToken(string userId)
    {
        // Ключ подписи берём из конфигурации и превращаем в байты.
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["jwt:Key"]!));
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, userId) };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
