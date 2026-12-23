using Auth.DTOs.Auth;
using Auth.Models;
using Auth.Repositories;
using Microsoft.AspNetCore.Identity;
using Shared.Errors;
using Npgsql;
using Users.Repositories;
using Profile = Users.Models.User;

namespace Auth.Services;

// Бизнес-логика авторизации: регистрация, вход и получение профиля.
public class AuthService
{
    private readonly NpgsqlConnection _db;
    private readonly UserRepository _userRepository;
    private readonly AuthRepository _authRepository;
    private readonly ServiceToken _serviceToken;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthService(
        NpgsqlConnection db,
        UserRepository userRepository,
        AuthRepository authRepository,
        ServiceToken serviceToken,
        IPasswordHasher<User> passwordHasher)
    {
        _db = db;
        _userRepository = userRepository;
        _authRepository = authRepository;
        _serviceToken = serviceToken;
        _passwordHasher = passwordHasher;
    }

    // Возвращает профиль по id или кидает 404, если пользователя нет.
    public async Task<DtoUserResponse> GetUserByIdAsync(string userId)
    {
        var user = await _userRepository.FindUserById(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        return new DtoUserResponse(user);
    }

    // Проверяет email и пароль и выдаёт JWT при успехе.
    public async Task<string> CreateTokenAsync(string email, string password)
    {
        var user = await _authRepository.FindByEmailAsync(NormalizeEmail(email));

        // Одинаковый ответ для несуществующего email и неверного пароля,
        // чтобы не раскрывать, какие email зарегистрированы.
        if (user is null || !VerifyPassword(user, password))
            throw new UnauthorizedException("Неверный email или пароль");

        return _serviceToken.GenerateToken(user.Id);
    }

    // Регистрирует нового пользователя, если email ещё не занят.
    public async Task<DtoUserResponse> CreateUserAsync(DtoCreateUser request)
    {
        var email = NormalizeEmail(request.email);

        var user = new User { Email = email };

        // Пароль сохраняем только в виде хеша.
        user.PasswordHash = _passwordHasher.HashPassword(user, request.password);

        var profile = new Profile
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = request.firstName.Trim(),
            LastName = request.lastName.Trim(),
            CreatedAt = user.CreatedAt
        };

        await _db.OpenAsync();
        await using var transaction = await _db.BeginTransactionAsync();
        try
        {
            await _authRepository.InsertAsync(user, transaction);
            await _userRepository.InsertAsync(profile, transaction);
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        return new DtoUserResponse(profile);
    }

    // Сверяет пароль с сохранённым хешем; любой неуспех считается ошибкой.
    private bool VerifyPassword(User user, string password) =>
        _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password)
            != PasswordVerificationResult.Failed;

    // Приводит email к единому виду: без пробелов и в нижнем регистре.
    private static string NormalizeEmail(string email) =>
        email.Trim().ToLowerInvariant();
}
