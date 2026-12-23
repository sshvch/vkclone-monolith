using Auth.Models;
using Dapper;
using Npgsql;
using Shared.Errors;

namespace Auth.Repositories;

public class AuthRepository(NpgsqlConnection db)
{
    public Task<User?> FindByEmailAsync(string email) =>
        db.QuerySingleOrDefaultAsync<User>("SELECT * FROM auth_users WHERE email=@email", new { email });

    public async Task InsertAsync(User user, NpgsqlTransaction transaction)
    {
        var inserted = await db.ExecuteAsync("""
            INSERT INTO auth_users(id,email,password_hash,created_at)
            VALUES (@Id,@Email,@PasswordHash,@CreatedAt)
            ON CONFLICT (email) DO NOTHING
            """, user, transaction);
        if (inserted == 0) throw new ConflictException("Пользователь с таким email уже существует");
    }
}
