using Dapper;
using Npgsql;
using Users.Models;

namespace Users.Repositories;

public class FriendshipRepository(NpgsqlConnection db)
{
    public Task<Friendship?> FindByIdAsync(string id) =>
        db.QuerySingleOrDefaultAsync<Friendship>("SELECT * FROM friendships WHERE id=@id", new { id });

    public Task<Friendship?> FindBetweenAsync(string firstUserId, string secondUserId)
    {
        var (a,b) = Friendship.OrderPair(firstUserId, secondUserId);
        return db.QuerySingleOrDefaultAsync<Friendship>(
            "SELECT * FROM friendships WHERE user_a=@a AND user_b=@b", new { a,b });
    }

    private const string Other = "SELECT CASE WHEN user_a=@userId THEN user_b ELSE user_a END FROM friendships ";
    private const string Accepted = "WHERE status='accepted' AND @userId IN (user_a,user_b)";

    public async Task<List<string>> GetFriendIdsAsync(string userId) =>
        (await db.QueryAsync<string>(Other + Accepted, new { userId })).AsList();

    public async Task<List<Friendship>> GetIncomingPendingAsync(string userId) =>
        (await db.QueryAsync<Friendship>("""
            SELECT * FROM friendships WHERE status='pending' AND requested_by<>@userId
            AND @userId IN (user_a,user_b) ORDER BY created_at DESC
            """, new { userId })).AsList();

    public async Task<List<string>> GetOutgoingPendingIdsAsync(string userId) =>
        (await db.QueryAsync<string>(Other + "WHERE status='pending' AND requested_by=@userId", new { userId })).AsList();

    // При повторной отправке после отказа выдаём новый id, чтобы старый ответ не затронул новую заявку.
    public async Task<bool> TrySendAsync(Friendship request) =>
        await db.ExecuteAsync("""
            INSERT INTO friendships(id,user_a,user_b,status,requested_by,is_read,created_at,updated_at)
            VALUES (@Id,@UserA,@UserB,@Status,@RequestedBy,false,@CreatedAt,@UpdatedAt)
            ON CONFLICT (user_a,user_b) DO UPDATE SET
                id=excluded.id,status='pending',requested_by=excluded.requested_by,
                is_read=false,created_at=excluded.created_at,updated_at=excluded.updated_at
            WHERE friendships.status='declined'
            """, request) == 1;

    public async Task<bool> TryProcessAsync(string id, string userId, string status) =>
        await db.ExecuteAsync("""
            UPDATE friendships SET status=@status,is_read=true,updated_at=now()
            WHERE id=@id AND status='pending' AND requested_by<>@userId AND @userId IN (user_a,user_b)
            """, new { id, userId, status }) == 1;

    public Task DeleteBetweenAsync(string firstUserId, string secondUserId)
    {
        var (a,b) = Friendship.OrderPair(firstUserId, secondUserId);
        return db.ExecuteAsync("DELETE FROM friendships WHERE user_a=@a AND user_b=@b AND status='accepted'", new { a,b });
    }

    public Task<long> CountAcceptedAsync(string userId) =>
        db.ExecuteScalarAsync<long>("SELECT count(*) FROM friendships " + Accepted, new { userId });

    public async Task<Dictionary<string, int>> CountAcceptedForUsersAsync(IEnumerable<string> userIds)
    {
        var counts = userIds.Distinct().ToDictionary(id => id, _ => 0);
        var rows = await db.QueryAsync<(string Id,int Count)>("""
            SELECT member,count(*)::int FROM (
                SELECT user_a AS member FROM friendships WHERE status='accepted' AND user_a=ANY(@ids)
                UNION ALL
                SELECT user_b FROM friendships WHERE status='accepted' AND user_b=ANY(@ids)
            ) members GROUP BY member
            """, new { ids = counts.Keys.ToArray() });
        foreach (var row in rows) counts[row.Id] = row.Count;
        return counts;
    }
}
