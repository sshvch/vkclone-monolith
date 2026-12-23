using Content.Models;
using Dapper;
using Npgsql;
using Shared;

namespace Content.Repositories;

public class PostRepository(NpgsqlConnection db)
{
    public Task InsertAsync(Post post)
    {
        var file = post.Attachment;
        return db.ExecuteAsync("""
            INSERT INTO posts(id,author_id,text,image_url,created_at,name,image_type,data)
            VALUES (@Id,@AuthorId,@Text,@ImageUrl,@CreatedAt,@Name,@ImageType,@Data)
            """, new {
                post.Id, post.AuthorId, post.Text, post.ImageUrl, post.CreatedAt,
                Name = file?.Name, ImageType = file?.ImageType, Data = file?.Data
            });
    }

    // Массив идентификаторов сохраняет формат ответа для веб-клиента и Android.
    private const string SelectPost = """
        SELECT p.id,p.author_id,p.text,p.image_url,p.created_at,
               ARRAY(SELECT user_id FROM likes WHERE post_id=p.id ORDER BY created_at,user_id) AS likes,
               p.name,p.image_type,octet_length(p.data)::bigint AS size,
               u.id,u.first_name,u.last_name,u.avatar_url
        FROM posts p LEFT JOIN users u ON u.id=p.author_id
        """;

    private Task<IEnumerable<Post>> ReadAsync(string clause, object args) =>
        db.QueryAsync<Post, Attachment, Author, Post>(SelectPost + " " + clause, (post, file, author) =>
        {
            post.Attachment = file;
            post.Author = author;
            return post;
        }, args, splitOn: "name,id");

    public async Task<List<Post>> GetFeedAsync(int page, int pageSize) =>
        (await ReadAsync("ORDER BY p.created_at DESC,p.id LIMIT @pageSize OFFSET @skip",
            new { pageSize, skip = (page-1)*pageSize })).AsList();

    public Task<long> CountAsync() => db.ExecuteScalarAsync<long>("SELECT count(*) FROM posts");

    public async Task<Post?> FindByIdAsync(string postId) =>
        (await ReadAsync("WHERE p.id=@postId", new { postId })).SingleOrDefault();

    public Task<Attachment?> GetImageAsync(string id) =>
        db.QuerySingleOrDefaultAsync<Attachment>(
            "SELECT name,image_type,data FROM posts WHERE id=@id AND data IS NOT NULL", new { id });

    public Task DeleteAsync(string postId) => db.ExecuteAsync("DELETE FROM posts WHERE id=@postId", new { postId });

    public Task AddLikeAsync(string postId, string userId) => db.ExecuteAsync("""
        INSERT INTO likes(post_id,user_id)
        SELECT id,@userId FROM posts WHERE id=@postId
        ON CONFLICT (post_id,user_id) DO NOTHING
        """, new { postId, userId });

    public Task RemoveLikeAsync(string postId, string userId) =>
        db.ExecuteAsync("DELETE FROM likes WHERE post_id=@postId AND user_id=@userId", new { postId, userId });

    public Task<IEnumerable<LikeNotification>> GetNotificationsAsync(string userId) =>
        db.QueryAsync<LikeNotification>("""
            SELECT l.id,l.post_id,l.created_at,l.is_read,u.first_name,u.last_name,u.avatar_url,
                   left(p.text,100) AS preview
            FROM likes l JOIN posts p ON p.id=l.post_id JOIN users u ON u.id=l.user_id
            WHERE p.author_id=@userId AND l.user_id<>@userId ORDER BY l.created_at DESC
            """, new { userId });

    public Task<int> MarkReadAsync(Guid id, string userId) => db.ExecuteAsync("""
        UPDATE likes l SET is_read=true FROM posts p
        WHERE l.id=@id AND p.id=l.post_id AND p.author_id=@userId AND l.user_id<>@userId
        """, new { id, userId });
}
