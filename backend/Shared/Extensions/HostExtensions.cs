using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Shared.Extensions;

// Общие настройки хоста: структурированные логи Serilog.
public static class HostExtensions
{
    /// <summary>
    /// Структурированные логи в консоль (Serilog).
    /// </summary>
    public static IHostBuilder UseAppSerilog(this IHostBuilder host) =>
        host.UseSerilog((context, services, configuration) => configuration
            .ReadFrom.Configuration(context.Configuration)
            .Enrich.FromLogContext()
            .WriteTo.Console());

    // Включает логирование каждого HTTP-запроса через Serilog.
    public static WebApplication UseAppRequestLogging(this WebApplication app)
    {
        app.UseSerilogRequestLogging();
        return app;
    }
}
