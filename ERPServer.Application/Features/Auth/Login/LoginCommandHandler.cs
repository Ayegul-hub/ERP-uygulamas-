using ERPServer.Application.Services;
using ERPServer.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TS.Result;

namespace ERPServer.Application.Features.Auth.Login;
internal sealed class LoginCommandHandler(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    IJwtProvider jwtProvider,
    ILogger<LoginCommandHandler> logger) : IRequestHandler<LoginCommand, Result<LoginCommandResponse>>
{
    public async Task<Result<LoginCommandResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // 1️⃣ Request null kontrolü
            if (request is null)
            {
                return (400, "Giriş bilgileri eksik.");
            }

            // 2️⃣ Email/UserName ve Password boş kontrolü (NullReference önleme)
            if (string.IsNullOrWhiteSpace(request.EmailOrUserName))
            {
                return (400, "Kullanıcı adı veya e-posta girilmedi.");
            }
            if (string.IsNullOrWhiteSpace(request.Password))
            {
                return (400, "Şifre girilmedi.");
            }

            // EmailOrUserName'i normalize et (trim ve case-insensitive arama için)
            var normalizedEmailOrUserName = request.EmailOrUserName.Trim();

            AppUser? user = await userManager.Users
                .FirstOrDefaultAsync(p =>
                (p.UserName != null && p.UserName.ToLower() == normalizedEmailOrUserName.ToLower()) ||
                (p.Email != null && p.Email.ToLower() == normalizedEmailOrUserName.ToLower()),
                cancellationToken);

            // 3️⃣ user null ise → 401 (NotFound değil, güvenlik için "kullanıcı bulunamadı")
            if (user is null)
            {
                logger.LogWarning("Login başarısız: Kullanıcı bulunamadı. EmailOrUserName: {EmailOrUserName}", request.EmailOrUserName);
                return (401, "Kullanıcı bulunamadı");
            }

            logger.LogInformation("Login denemesi: UserName={UserName}, Email={Email}, EmailConfirmed={EmailConfirmed}", 
                user.UserName, user.Email, user.EmailConfirmed);

            SignInResult signInResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, true);

            // 4️⃣ signInResult null kontrolü (Identity nadiren null döner, yine de güvenli)
            if (signInResult is null)
            {
                return (500, "Giriş doğrulama sonucu alınamadı.");
            }

            if (signInResult.IsLockedOut)
            {
                TimeSpan? timeSpan = user.LockoutEnd - DateTime.UtcNow;
                if (timeSpan is not null)
                    return (403, $"Şifrenizi 3 defa yanlış girdiğiniz için kullanıcı {Math.Ceiling(timeSpan.Value.TotalMinutes)} dakika süreyle bloke edilmiştir");
                else
                    return (403, "Kullanıcınız 3 kez yanlış şifre girdiği için 5 dakika süreyle bloke edilmiştir");
            }

            if (signInResult.IsNotAllowed)
            {
                return (403, "Mail adresiniz onaylı değil");
            }

            if (!signInResult.Succeeded)
            {
                logger.LogWarning("Login başarısız: Şifre yanlış. UserName={UserName}, IsLockedOut={IsLockedOut}, IsNotAllowed={IsNotAllowed}", 
                    user.UserName, signInResult.IsLockedOut, signInResult.IsNotAllowed);
                return (401, "Şifreniz yanlış");
            }

            var loginResponse = await jwtProvider.CreateToken(user);
            
            // TS.Result implicit conversion - direkt değer döndürülüyor
            // Ama açıkça Result oluşturup StatusCode'u 200 yapalım (güvenli)
            var result = new Result<LoginCommandResponse>(loginResponse);
            result.StatusCode = 200; // Başarılı yanıt için açıkça 200
            return result;
        }
        catch (Exception ex)
        {
            // Tüm hataları yakala ve detaylı mesaj döndür
            return (500, $"Giriş işlemi sırasında bir hata oluştu: {ex.Message}. Detay: {ex.GetType().Name}");
        }
    }
}
