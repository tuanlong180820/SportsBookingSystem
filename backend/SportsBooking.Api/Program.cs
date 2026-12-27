using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Npgsql;
using SportsBooking.Api.Data;
using SportsBooking.Api.Infrastructure;
using SportsBooking.Api.Modules.Bookings.Services;
using SportsBooking.Api.Workers;
using SportsBooking.Api.Modules.Administration.Services;

var builder = WebApplication.CreateBuilder(args);

// Vercel Container Runtime forwards requests to the port configured by PORT.
// Locally, Docker Compose still supplies ASPNETCORE_URLS=http://+:8080.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

var rawConnectionString = builder.Configuration.GetConnectionString("Default");
var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "SportsBooking";

if (builder.Environment.IsProduction())
{
    if (string.IsNullOrWhiteSpace(rawConnectionString))
        throw new InvalidOperationException("Missing ConnectionStrings__Default environment variable.");
    if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
        throw new InvalidOperationException("Jwt__Key must be configured with a secret of at least 32 characters.");
}
else
{
    rawConnectionString ??= "Host=localhost;Port=5432;Database=sportsbooking;Username=postgres;Password=postgres123";
    jwtKey ??= "LOCAL_DEVELOPMENT_ONLY_CHANGE_THIS_KEY_1234567890";
}

var connectionString = NormalizePostgresConnectionString(rawConnectionString!);
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddSingleton(new TokenService(jwtKey, jwtIssuer));
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<MaintenanceService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = System.Security.Claims.ClaimTypes.NameIdentifier,
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Sports Booking API",
        Version = "v1",
        Description = "API quản lý và đặt lịch sân thể thao"
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập JWT token. Ví dụ: Bearer eyJ..."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var configuredOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>();
var origins = configuredOrigins is { Length: > 0 }
    ? configuredOrigins
    : new[] { "http://localhost:5173", "http://localhost:3000" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddScoped<MaintenanceService>();
builder.Services.AddScoped<BookingService>();


var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("Frontend");
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await InitializeDatabaseAsync(app);

app.MapGet("/", () => Results.Ok(new
{
    name = "Sports Booking API",
    status = "running",
    swagger = "/swagger"
}));

app.Run();

static string NormalizePostgresConnectionString(string value)
{
    // Neon commonly provides a postgres:// URI. Npgsql expects its key/value format.
    if (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        return value;

    var uri = new Uri(value);
    var userInfo = uri.UserInfo.Split(':', 2);
    if (userInfo.Length != 2)
        throw new InvalidOperationException("Invalid PostgreSQL URI: username/password are missing.");

    var builder = new NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.IsDefaultPort ? 5432 : uri.Port,
        Username = Uri.UnescapeDataString(userInfo[0]),
        Password = Uri.UnescapeDataString(userInfo[1]),
        Database = uri.AbsolutePath.TrimStart('/'),
        SslMode = SslMode.Require
    };
    return builder.ConnectionString;
}


static async Task InitializeDatabaseAsync(WebApplication app)
{
    const int maxAttempts = 12;

    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            await using var scope = app.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            // Áp dụng các Migration vào Neon PostgreSQL
            await db.Database.MigrateAsync();

            // Chỉ khởi tạo dữ liệu một lần
            await SeedData.InitializeAsync(
                db,
                seedDemoUsers: app.Environment.IsDevelopment());

            app.Logger.LogInformation(
                "Database migrations and seeding completed.");

            return;
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            app.Logger.LogWarning(
                ex,
                "Database is not ready. Retry {Attempt}/{MaxAttempts}.",
                attempt,
                maxAttempts);

            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }

    throw new InvalidOperationException(
        "Cannot connect to or initialize PostgreSQL.");
}

public partial class Program { }
