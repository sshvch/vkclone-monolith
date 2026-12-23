using Content.Models;
using Npgsql;
using Dapper;

namespace Content.Repositories;

public class CommentRepository(NpgsqlConnection db)
{
    public Task InsertAsync(Comment comment) => db.ExecuteAsync("""
        INSERT INTO comments(id,post_id,author_id,text,created_at)
        VALUES (@Id,@PostId,@AuthorId,@Text,@CreatedAt)
        """, comment);

    public async Task<List<Comment>> GetByPostIdAsync(string postId) =>
        (await db.QueryAsync<Comment, Author, Comment>("""
            SELECT c.id,c.post_id,c.author_id,c.text,c.created_at,u.id,u.first_name,u.last_name,u.avatar_url
            FROM comments c LEFT JOIN users u ON u.id=c.author_id
            WHERE c.post_id=@postId ORDER BY c.created_at,c.id
            """, (comment, author) =>
            {
                comment.Author = author;
                return comment;
            }, new { postId }, splitOn: "id")).AsList();

    public Task<Comment?> FindByIdAsync(string commentId) =>
        db.QuerySingleOrDefaultAsync<Comment>("SELECT * FROM comments WHERE id=@commentId", new { commentId });

    public Task DeleteAsync(string commentId) =>
        db.ExecuteAsync("DELETE FROM comments WHERE id=@commentId", new { commentId });
}
