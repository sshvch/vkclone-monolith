using Dapper;
using Npgsql;
using Users.Models;

namespace Users.Repositories;

public class UserRepository(NpgsqlConnection db)
{
    public Task<User?> FindUserById(string userId) =>
        db.QuerySingleOrDefaultAsync<User>("""
            SELECT u.id,u.first_name,u.last_name,u.city,u.phone,u.avatar_url,u.status,u.is_deleted,
                   a.email,a.created_at FROM users u JOIN auth_users a USING(id)
            WHERE u.id=@userId
            """, new { userId });

    public Task InsertAsync(User user, NpgsqlTransaction transaction) => db.ExecuteAsync("""
        INSERT INTO users(id,first_name,last_name)
        VALUES (@Id,@FirstName,@LastName)
        """, user, transaction);

    public Task UpdateAsync(User user) => db.ExecuteAsync("""
        UPDATE users SET first_name=@FirstName,last_name=@LastName,city=@City,phone=@Phone,
            status=@Status,is_deleted=@IsDeleted WHERE id=@Id
        """, user);

    public Task SaveAvatarAsync(string userId, Shared.Attachment image) => db.ExecuteAsync("""
        UPDATE users SET avatar_url=@url, avatar_type=@ImageType, avatar_data=@Data WHERE id=@userId
        """, new { userId, url = $"/api/users/avatars/{Guid.NewGuid():N}", image.ImageType, image.Data });

    public Task DeleteAvatarAsync(string userId) => db.ExecuteAsync("""
        UPDATE users SET avatar_url=NULL, avatar_type=NULL, avatar_data=NULL WHERE id=@userId
        """, new { userId });

    public Task<Shared.Attachment?> GetAvatarAsync(string version) =>
        db.QuerySingleOrDefaultAsync<Shared.Attachment>("""
            SELECT avatar_type AS image_type, avatar_data AS data FROM users
            WHERE avatar_url=@url AND avatar_data IS NOT NULL
            """, new { url = "/api/users/avatars/" + version });

    private const string Card = "SELECT id,first_name,last_name,city,avatar_url";

    private const string Filter = """
         FROM users WHERE id<>@excludeUserId AND NOT is_deleted AND
         (strpos(lower(first_name),lower(@term))>0 OR strpos(lower(last_name),lower(@term))>0)
        """;

    public async Task<List<User>> GetUsersAsync(string excludeUserId, int page, int pageSize, string? search) =>
        (await db.QueryAsync<User>(Card + Filter +
            " ORDER BY first_name,last_name,id LIMIT @pageSize OFFSET @skip",
            new { excludeUserId, term = search?.Trim() ?? "", pageSize, skip = (page-1)*pageSize })).AsList();

    public Task<long> CountUsersAsync(string excludeUserId, string? search) =>
        db.ExecuteScalarAsync<long>("SELECT count(*)" + Filter, new { excludeUserId, term = search?.Trim() ?? "" });

    public async Task<List<User>> FindByIdsAsync(IEnumerable<string> ids) =>
        (await db.QueryAsync<User>(Card + " FROM users WHERE id=ANY(@ids)", new { ids = ids.ToArray() })).AsList();
}
