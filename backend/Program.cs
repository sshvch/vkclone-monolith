using Auth.Repositories;
using Auth.Services;
using Chat.Hubs;
using Chat.Repositories;
using Chat.Services;
using Content.Repositories;
using Content.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Shared.Errors;
using Shared.Extensions;
using Users.Repositories;
using Users.Services;

var builder = WebApplication.CreateBuilder(args);

// Логирование через общий Serilog.
builder.Host.UseAppSerilog();

// Общая инфраструктура: PostgreSQL, JWT, CORS, Swagger и health-checks.
builder.Services.AddPostgres(builder.Configuration);

// Токен для SignalR приходит в query-параметре access_token:
// браузерный клиент не может передать заголовок Authorization при подключении к хабу.
builder.Services.AddJwtAuthentication(options =>
{
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;

            if (!string.IsNullOrEmpty(accessToken) &&
                path.StartsWithSegments("/hubs/chat"))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAppCors(builder.Configuration);
builder.Services.AddSwaggerWithAuth();
builder.Services.AddAppHealthChecks();

// --- Авторизация ---
builder.Services.AddScoped<AuthRepository>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ServiceToken>();
builder.Services.AddScoped<IPasswordHasher<Auth.Models.User>, PasswordHasher<Auth.Models.User>>();

// --- Профили, друзья и заявки ---
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<FriendshipRepository>();
builder.Services.AddScoped<NotificationRepository>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<FriendRequestService>();

// --- Посты и комментарии ---
builder.Services.AddScoped<PostRepository>();
builder.Services.AddScoped<CommentRepository>();
builder.Services.AddScoped<PostService>();
builder.Services.AddScoped<CommentService>();

// --- Чат ---
builder.Services.AddScoped<MessageRepository>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddSignalR();

builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
    options.InvalidModelStateResponseFactory = AppExceptionHandler.InvalidModel);
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    var problem = context.ProblemDetails;
    problem.Title = AppExceptionHandler.TitleFor(problem.Status ?? context.HttpContext.Response.StatusCode);
    problem.Instance ??= context.HttpContext.Request.Path;
});

var app = builder.Build();

// Обработка ошибок и логирование запросов — первыми в цепочке.
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAppRequestLogging();

await app.Services.InitializeDatabaseAsync();

// Swagger доступен только в режиме разработки.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Статические файлы React.
var webRoot = app.Environment.WebRootPath
    ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
Directory.CreateDirectory(webRoot);

// Сначала отдаём статику, затем API и хаб, затем SPA-fallback на index.html.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors(ServiceCollectionExtensions.CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapHealthChecks("/health");

// Любой неизвестный путь, кроме API/хаба/health, отдаёт index.html:
// так работают прямые ссылки и перезагрузка страницы в браузере.
app.MapFallback(async context =>
{
    if (context.Request.Path.StartsWithSegments("/api") ||
        context.Request.Path.StartsWithSegments("/hubs") ||
        context.Request.Path.StartsWithSegments("/health") ||
        context.Request.Path.StartsWithSegments("/swagger"))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    var indexPath = Path.Combine(webRoot, "index.html");
    if (!File.Exists(indexPath))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.SendFileAsync(indexPath);
});

app.Run();
