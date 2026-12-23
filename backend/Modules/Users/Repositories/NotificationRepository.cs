using Dapper;
using Npgsql;

namespace Users.Repositories;

public class NotificationRepository(NpgsqlConnection db)
{
    public Task<long> CountUnreadAsync(string userId) =>
        db.ExecuteScalarAsync<long>("""
            SELECT
                (SELECT count(*) FROM friendships
                 WHERE status='pending' AND NOT is_read AND requested_by<>@userId
                 AND @userId IN (user_a,user_b))
                +
                (SELECT count(*) FROM likes l JOIN posts p ON p.id=l.post_id
                 WHERE p.author_id=@userId AND l.user_id<>@userId AND NOT l.is_read)
            """, new { userId });
}
