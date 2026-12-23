import './PostComments.css';
import { useEffect, useState } from 'react';
import { api, getErrorMessage } from '../api/client';
import { formatDateTime, getFullName } from '../utils/user';
import UserAvatar from './UserAvatar';

// Блок комментариев под постом: загрузка, отправка и удаление.
function PostComments({ postId, currentUser }) {
  // Список комментариев, их авторы и состояния загрузки/отправки.
  const [comments, setComments] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [text, setText] = useState('');
  const [sending, setSending] = useState(false);
  const [deletingId, setDeletingId] = useState(null);

  // Загружает комментарии поста и подтягивает данные их авторов.
  useEffect(() => {
    let cancelled = false;

    api
      .get(`/comments/${postId}`)
      .then(({ data }) => {
        if (cancelled) return;
        setComments(data);
      })
      .catch((err) => {
        if (cancelled) return;
        setError(getErrorMessage(err, 'Не удалось загрузить комментарии'));
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      // Отменяем обновление состояния, если компонент уже размонтирован.
      cancelled = true;
    };
  }, [postId]);

  // Отправляет новый комментарий и добавляет его в список.
  const send = async (event) => {
    event.preventDefault();

    if (!text.trim()) return;

    setSending(true);
    setError('');

    try {
      const { data } = await api.post('/comments', { postId, text });
      setComments((prev) => [...prev, { ...data, author: currentUser }]);
      setText('');
    } catch (err) {
      setError(getErrorMessage(err, 'Не удалось отправить комментарий'));
    } finally {
      setSending(false);
    }
  };

  // Удаляет комментарий после подтверждения пользователя.
  const deleteComment = async (comment) => {
    if (!window.confirm('Удалить комментарий?')) return;

    setDeletingId(comment.id);
    setError('');

    try {
      await api.delete(`/comments/${comment.id}`);
      setComments((prev) => prev.filter((item) => item.id !== comment.id));
    } catch (err) {
      setError(getErrorMessage(err, 'Не удалось удалить комментарий'));
    } finally {
      setDeletingId(null);
    }
  };

  return (
    <div className="comments">
      {error && <div className="message error">{error}</div>}

      {loading && <div className="comments__empty">Загружаем комментарии...</div>}

      {!loading && comments.length === 0 && (
        <div className="comments__empty">Комментариев пока нет.</div>
      )}

      {comments.map((comment) => {
        const author = comment.author;

        return (
          <div key={comment.id} className="comment">
            <UserAvatar user={author || {}} />
            <div className="comment__body">
              <div className="comment__head">
                <span className="comment__name">
                  {author ? getFullName(author) : 'Пользователь'}
                </span>
                <span className="comment__date">{formatDateTime(comment.createdAt)}</span>
                {comment.authorId === currentUser.id && (
                  <button
                    type="button"
                    className="comment__delete"
                    onClick={() => deleteComment(comment)}
                    disabled={deletingId === comment.id}
                  >
                    {deletingId === comment.id ? 'Удаляем...' : 'Удалить'}
                  </button>
                )}
              </div>
              <p className="comment__text">{comment.text}</p>
            </div>
          </div>
        );
      })}

      <form className="comment-form" onSubmit={send}>
        <input
          value={text}
          onChange={(event) => setText(event.target.value)}
          placeholder="Написать комментарий"
          maxLength={2000}
        />
        <button type="submit" disabled={sending || !text.trim()}>
          {sending ? 'Отправляем...' : 'Отправить'}
        </button>
      </form>
    </div>
  );
}

export default PostComments;
