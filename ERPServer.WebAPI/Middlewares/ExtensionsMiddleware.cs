using ERPServer.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ERPServer.WebAPI.Middlewares;
public static class ExtensionsMiddleware
{
    public static void CreateFirstUser(WebApplication app)
    {
        using var scoped = app.Services.CreateScope();
        var userManager = scoped.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        try
        {
            var existingUser = userManager.Users.AsNoTracking().FirstOrDefault(p => p.UserName == "admin");

            if (existingUser == null)
            {
                var user = new AppUser
                {
                    UserName = "admin",
                    Email = "admin@admin.com",
                    FirstName = "Taner",
                    LastName = "Saydam",
                    EmailConfirmed = true
                };

                var result = userManager.CreateAsync(user, "1").GetAwaiter().GetResult();
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    var logger = scoped.ServiceProvider.GetService<Microsoft.Extensions.Logging.ILogger<object>>();
                    logger?.LogError("Admin kullanıcısı oluşturulamadı: {Errors}", errors);
                    throw new InvalidOperationException($"Admin kullanıcısı oluşturulamadı: {errors}");
                }
                else
                {
                    var logger = scoped.ServiceProvider.GetService<Microsoft.Extensions.Logging.ILogger<object>>();
                    logger?.LogInformation("Admin kullanıcısı başarıyla oluşturuldu: admin / 1");
                }
            }
            else
            {
                var logger = scoped.ServiceProvider.GetService<Microsoft.Extensions.Logging.ILogger<object>>();
                logger?.LogInformation("Admin kullanıcısı zaten mevcut: {EmailConfirmed}", existingUser.EmailConfirmed);
                
                // Admin kullanıcısının şifresini sıfırla ve email'i onayla (güvenli giriş için)
                var userToUpdate = userManager.Users.FirstOrDefault(p => p.UserName == "admin");
                if (userToUpdate != null)
                {
                    // Email onaylı değilse onayla
                    if (!userToUpdate.EmailConfirmed)
                    {
                        userToUpdate.EmailConfirmed = true;
                        userManager.UpdateAsync(userToUpdate).GetAwaiter().GetResult();
                        logger?.LogInformation("Admin kullanıcısının email'i onaylandı");
                    }
                    
                    // Şifreyi sıfırla (admin / 1)
                    var token = userManager.GeneratePasswordResetTokenAsync(userToUpdate).GetAwaiter().GetResult();
                    var resetResult = userManager.ResetPasswordAsync(userToUpdate, token, "1").GetAwaiter().GetResult();
                    if (resetResult.Succeeded)
                    {
                        logger?.LogInformation("Admin kullanıcısının şifresi sıfırlandı: admin / 1");
                    }
                    else
                    {
                        var errors = string.Join(", ", resetResult.Errors.Select(e => e.Description));
                        logger?.LogWarning("Admin şifresi sıfırlanamadı: {Errors}", errors);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // Uygulama yine de başlasın; admin yoksa login'de "kullanıcı bulunamadı" döner
            // Ama hatayı logla ki sorun görülsün
            var logger = scoped.ServiceProvider.GetService<Microsoft.Extensions.Logging.ILogger<object>>();
            logger?.LogError(ex, "CreateFirstUser hatası: {Message}", ex.Message);
        }
    }
}
