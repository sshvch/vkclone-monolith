using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.WebUtilities;
using Npgsql;
using Dapper;

using Shared.Health;

namespace Shared.Extensions;

/// <summary>
/// Общая инфраструктура модулей: PostgreSQL, JWT, CORS, Swagger,
/// health checks.
/// </summary>
public static class ServiceCollectionExtensions
{
    // Имя CORS-политики, чтобы не писать строку в разных местах.
    public const string CorsPolicy = "AllowReact";

    public static IServiceCollection AddPostgres(this IServiceCollection services, IConfiguration config)
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        var connectionString = config.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Не задана ConnectionStrings:Postgres");
        services.AddSingleton(_ => NpgsqlDataSource.Create(ToNpgsqlConnectionString(connectionString)));
        return services.AddScoped(sp => sp.GetRequiredService<NpgsqlDataSource>().CreateConnection());
    }

    // Render задаёт строку подключения в формате postgresql://, а Npgsql ждёт пары Ключ=Значение.
    private static string ToNpgsqlConnectionString(string connectionString)
    {
        if (!connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return connectionString;
        }

        var uri = new Uri(connectionString);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty
        };

        var query = QueryHelpers.ParseQuery(uri.Query);
        if (query.TryGetValue("sslmode", out var sslMode) &&
            Enum.TryParse<SslMode>(sslMode.ToString(), ignoreCase: true, out var parsedSslMode))
        {
            builder.SslMode = parsedSslMode;
        }

        return builder.ConnectionString;
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        await using var db = await services.GetRequiredService<NpgsqlDataSource>().OpenConnectionAsync();
        using var sql = new StreamReader(typeof(ServiceCollectionExtensions).Assembly
            .GetManifestResourceStream("Shared.schema.sql")!);
        await db.ExecuteAsync(await sql.ReadToEndAsync());
    }

    // Настраивает JWT-аутентификацию: проверку подписи, срока и издателя.
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        Action<JwtBearerOptions>? configure = null)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IConfiguration>((options, configuration) =>
            {
                var key = configuration["Jwt:Key"]
                    ?? throw new InvalidOperationException("Jwt:Key не настроен");

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    // Проверяем все ключевые поля токена, чтобы отсечь подделки.
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidAudience = configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
                };

                configure?.Invoke(options);
            });

        services.AddAuthorization();
        return services;
    }

    // Разрешает запросы с фронтенда; адреса берутся из конфигурации.
    public static IServiceCollection AddAppCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
        // Если список не задан, используем адреса локальной разработки.
        if (origins is null || origins.Length == 0)
        {
            origins =
            [
                "http://localhost:5173",
                "http://127.0.0.1:5173",
                "http://localhost:8080"
            ];
        }

        services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicy, policy =>
                policy.WithOrigins(origins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials());
        });

        return services;
    }

    // Настраивает Swagger и кнопку авторизации по Bearer-токену.
    public static IServiceCollection AddSwaggerWithAuth(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "VK Clone API",
                Version = "v1",
                Description = "Учебный аналог VK: авторизация, профили, друзья, лента и чат."
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Вставьте JWT, полученный в /api/auth/login"
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });

        return services;
    }

    // Добавляет health checks, включая проверку доступности PostgreSQL.
    public static IServiceCollection AddAppHealthChecks(this IServiceCollection services)
    {
        services
            .AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: ["ready"]);

        return services;
    }
}
