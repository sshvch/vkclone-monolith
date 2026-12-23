using Chat.Models;
using Dapper;
using Npgsql;
using Shared;

namespace Chat.Repositories;

public class MessageRepository(NpgsqlConnection db)
{
    public Task AddAsync(ChatMessage message)
    {
        var file = message.Attachment;
        return db.ExecuteAsync("""
            INSERT INTO messages(id,from_user_id,to_user_id,conversation_id,text,created_at,name,image_type,data)
            VALUES (@Id,@FromUserId,@ToUserId,@ConversationId,@Text,@CreatedAt,@Name,@ImageType,@Data)
            """, new {
                message.Id, message.FromUserId, message.ToUserId, message.ConversationId, message.Text,
                message.CreatedAt, Name = file?.Name, ImageType = file?.ImageType, Data = file?.Data
            });
    }

    public Task<Attachment?> GetFileAsync(string id, string userId) =>
        db.QuerySingleOrDefaultAsync<Attachment>("""
            SELECT name,image_type,data FROM messages
            WHERE id=@id AND @userId IN (from_user_id,to_user_id) AND data IS NOT NULL
            """, new { id, userId });

    public async Task<List<ChatMessage>> GetConversationAsync(string conversationId, int limit)
    {
        var messages = await db.QueryAsync<ChatMessage, Attachment, ChatMessage>("""
            SELECT id,from_user_id,to_user_id,conversation_id,text,created_at,
                   name,image_type,octet_length(data)::bigint AS size
            FROM messages WHERE conversation_id=@conversationId ORDER BY created_at DESC LIMIT @limit
            """, (message,file) => {
                message.Attachment = file;
                return message;
            }, new { conversationId, limit }, splitOn: "name");
        return messages.Reverse().ToList();
    }
}
