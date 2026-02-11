using ERPServer.Application.Features.Auth.Login;
using ERPServer.Application.Services;
using ERPServer.Domain.Entities;
using ERPServer.Infrastructure.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ERPServer.Infrastructure.Services;
internal class JwtProvider(
    UserManager<AppUser> userManager,
    IOptions<JwtOptions> jwtOptions) : IJwtProvider
{
    public async Task<LoginCommandResponse> CreateToken(AppUser user)
    {
        // 1️⃣ user null kontrolü
        if (user is null)
        {
            throw new ArgumentNullException(nameof(user), "Token oluşturmak için kullanıcı gereklidir.");
        }

        // 2️⃣ JWT config null kontrolü
        var options = jwtOptions?.Value ?? throw new InvalidOperationException("JWT yapılandırması bulunamadı (appsettings.json 'Jwt' bölümünü kontrol edin).");

        List<Claim> claims = new()
        {
            new Claim("Id", user.Id.ToString()),
            new Claim("Name", user.FullName ?? ""),
            new Claim("Email", user.Email ?? ""),
            new Claim("UserName", user.UserName ?? "")
        };

        DateTime expires = DateTime.UtcNow.AddMonths(1);

        if (string.IsNullOrWhiteSpace(options.SecretKey))
        {
            throw new InvalidOperationException("JWT SecretKey yapılandırılmamış");
        }

        var secretKeyBytes = Encoding.UTF8.GetBytes(options.SecretKey);
        if (secretKeyBytes.Length < 64)
        {
            throw new InvalidOperationException("JWT SecretKey en az 64 karakter olmalıdır (HmacSha512 için)");
        }

        var securityKey = new SymmetricSecurityKey(secretKeyBytes);

        // 3️⃣ Issuer/Audience boş olabilir; boşsa anlamlı hata ver
        var issuer = string.IsNullOrWhiteSpace(options.Issuer) ? "ERPServer" : options.Issuer;
        var audience = string.IsNullOrWhiteSpace(options.Audience) ? "ERPServer" : options.Audience;

        JwtSecurityToken jwtSecurityToken = new(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha512));

        JwtSecurityTokenHandler handler = new();

        string token = handler.WriteToken(jwtSecurityToken);

        string refreshToken = Guid.NewGuid().ToString();
        DateTime refreshTokenExpires = expires.AddHours(1);

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpires = refreshTokenExpires;

        // Refresh token güncellemesi başarısız olsa bile token döndür (giriş başarılı kalsın)
        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            // Sadece refresh token DB'de güncellenmedi; token yine de dönebilir
            refreshToken = user.RefreshToken ?? refreshToken;
            refreshTokenExpires = user.RefreshTokenExpires ?? refreshTokenExpires;
        }

        return new(token, refreshToken, refreshTokenExpires);
    }
}
