using ERPServer.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERPServer.Infrastructure;

public static class DatabaseStartup
{
    /// <summary>
    /// Connection string SQLite ise (Data Source=... ve Initial Catalog yok) veritabanını oluşturur.
    /// SQL Server yüklü olmadan çalıştırmak için kullanın.
    /// </summary>
    public static void EnsureSqliteCreated(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var conn = db.Database.GetConnectionString() ?? "";
        if (conn.Contains("Data Source=") && !conn.Contains("Initial Catalog="))
            db.Database.EnsureCreated();
    }
}
