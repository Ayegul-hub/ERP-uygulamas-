using DefaultCorsPolicyNugetPackage;
using ERPServer.Application;
using ERPServer.Infrastructure;
using ERPServer.WebAPI.Middlewares;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// SQLite kullanılıyorsa veritabanı yolunu proje klasörüne sabitle (500 hatasını önlemek için)
var connStr = builder.Configuration.GetConnectionString("SqlServer");
if (!string.IsNullOrEmpty(connStr) && connStr.TrimStart().StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)
    && !connStr.Contains("Initial Catalog="))
{
    var dbFileName = connStr.Replace("Data Source=", "").Trim();
    if (Path.GetFileName(dbFileName) == dbFileName) // sadece "erp.db" gibi relative ise
    {
        var fullPath = Path.Combine(builder.Environment.ContentRootPath, dbFileName);
        builder.Configuration["ConnectionStrings:SqlServer"] = $"Data Source={fullPath}";
    }
}

builder.Services.AddDefaultCors();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddExceptionHandler<ExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(setup =>
{
    var jwtSecuritySheme = new OpenApiSecurityScheme
    {
        BearerFormat = "JWT",
        Name = "JWT Authentication",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = JwtBearerDefaults.AuthenticationScheme,
        Description = "Put **_ONLY_** yourt JWT Bearer token on textbox below!",

        Reference = new OpenApiReference
        {
            Id = JwtBearerDefaults.AuthenticationScheme,
            Type = ReferenceType.SecurityScheme
        }
    };

    setup.AddSecurityDefinition(jwtSecuritySheme.Reference.Id, jwtSecuritySheme);

    setup.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    { jwtSecuritySheme, Array.Empty<string>() }
                });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.UseExceptionHandler();

app.MapControllers();

// SQLite kullanılıyorsa veritabanını oluştur (SQL Server yoksa çalışır)
DatabaseStartup.EnsureSqliteCreated(app.Services);

ExtensionsMiddleware.CreateFirstUser(app);

app.Run();
