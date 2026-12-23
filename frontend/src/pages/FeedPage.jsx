import Attachment, { FilePicker } from '../components/Attachment';
import { useCallback, useEffect, useState } from 'react';
import { api, fileBody, getErrorMessage } from '../api/client';
import { formatDateTime, getFullName } from '../utils/user';
import PostComments from '../components/PostComments';
import PublicProfileModal from '../components/PublicProfileModal';
import UserAvatar from '../components/UserAvatar';
import './FeedPage.css';

// Сколько постов на странице и пустая форма нового поста.
const PAGE_SIZE = 10;
const EMPTY_FORM = { text: '', file: null };

// Страница ленты: посты, лайки, комментарии и пагинация.
function FeedPage({ currentUser }) {
  const [posts, setPosts] = useState([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [form, setForm] = useState(EMPTY_FORM);
  const [publishing, setPublishing] = useState(false);
  const [likePending, setLikePending] = useState(null);
  const [deletingId, setDeletingId] = useState(null);
  const [openComments, setOpenComments] = useState({});
  const [selectedUserId, setSelectedUserId] = useState(null);

  // Загружает посты нужной страницы и данные их авторов.
  const loadFeed = useCallback((targetPage, signal) =>
    api.get('/posts/feed', { params: { page: targetPage, pageSize: PAGE_SIZE }, signal })
      .then(({ data }) => {
        setError('');
        setPosts(data.items);
        setTotal(data.total);
        setPage(data.page);
      })
      .catch(err => {
        if (!signal?.aborted) setError(getErrorMessage(err, 'Не удалось загрузить ленту'));
      })
      .finally(() => {
        if (!signal?.aborted) setLoading(false);
      }), []);

  function changePage(number) {
    setLoading(true);
    return loadFeed(number);
  }

  // При открытии ленты загружаем первую страницу.
  useEffect(() => {
    const controller = new AbortController();
    loadFeed(1, controller.signal);
    return () => controller.abort();
  }, [loadFeed]);

  // Публикует новый пост и перезагружает ленту.
  const publish = async (event) => {
    event.preventDefault();

    if ((!form.file && !form.text.trim())) return;

    setPublishing(true);
    setError('');

    try {
      if (form.file) await api.post('/posts/image', fileBody(form.file, form.text));
      else await api.post('/posts', { text: form.text });

      setForm(EMPTY_FORM);
      await changePage(1);
    } catch (err) {
      setError(getErrorMessage(err, 'Не удалось опубликовать пост'));
    } finally {
      setPublishing(false);
    }
  };

  // Открывает и закрывает блок комментариев у поста.
  const toggleComments = (postId) => {
    setOpenComments((prev) => ({ ...prev, [postId]: !prev[postId] }));
  };

  // Ставит или убирает лайк в зависимости от текущего состояния.
  const toggleLike = async (post) => {
    const liked = Boolean(post.likes?.includes(currentUser.id));

    setLikePending(post.id);
    setError('');

    try {
      const { data } = liked
        ? await api.delete(`/posts/${post.id}/like`)
        : await api.post(`/posts/${post.id}/like`);

      setPosts((prev) => prev.map((item) => (item.id === post.id ? data : item)));
    } catch (err) {
      setError(getErrorMessage(err, liked ? 'Не удалось убрать лайк' : 'Не удалось поставить лайк'));
    } finally {
      setLikePending(null);
    }
  };

  // Удаляет свой пост после подтверждения.
  const deletePost = async (post) => {
    if (!window.confirm('Удалить пост?')) return;

    setDeletingId(post.id);
    setError('');

    try {
      await api.delete(`/posts/${post.id}`);
      setPosts((prev) => prev.filter((item) => item.id !== post.id));
      setTotal((prev) => Math.max(0, prev - 1));
    } catch (err) {
      setError(getErrorMessage(err, 'Не удалось удалить пост'));
    } finally {
      setDeletingId(null);
    }
  };

  // Общее число страниц для пагинации.
  const pagesCount = Math.max(1, Math.ceil(total / PAGE_SIZE));

  return (
    <div>
      <div className="page-head">
        <h1>Лента</h1>
        <button
          type="button"
          className="btn-friend btn-friend_secondary"
          onClick={() => changePage(page)}
          disabled={loading}
        >
          Обновить
        </button>
      </div>

      {error && <div className="message error">{error}</div>}

      <form className="post-form" onSubmit={publish}>
        <textarea
          value={form.text}
          onChange={(event) => setForm({ ...form, text: event.target.value })}
          placeholder="Что у вас нового?"
          rows={3} disabled={publishing}
          maxLength={5000}
        />
        <div className="compose-actions">
          <FilePicker imagesOnly file={form.file} onChange={file => setForm({ ...form, file })}
            onError={setError} disabled={publishing} />
          <button type="submit" disabled={publishing || (!form.file && !form.text.trim())}>
            {publishing ? 'Публикуем...' : 'Опубликовать'}
          </button>
        </div>
      </form>

      {loading && <div className="empty-state">Загружаем ленту...</div>}

      {!loading && posts.length === 0 && (
        <div className="empty-state">Постов пока нет. Опубликуйте первый!</div>
      )}

      {!loading &&
        posts.map((post) => {
          const author = post.author;
          const commentsOpen = Boolean(openComments[post.id]);
          const liked = Boolean(post.likes?.includes(currentUser.id));
          const isOwn = post.authorId === currentUser.id;

          return (
            <article key={post.id} className="post-card">
              <header className="post-card__head">
                <button
                  type="button"
                  className="post-card__author"
                  onClick={() => setSelectedUserId(post.authorId)}
                >
                  <UserAvatar user={author || {}} />
                  <span className="post-card__author-text">
                    <span className="post-card__name">
                      {author ? getFullName(author) : 'Пользователь'}
                    </span>
                    <span className="post-card__date">{formatDateTime(post.createdAt)}</span>
                  </span>
                </button>
              </header>

              {post.text && <p className="post-card__text">{post.text}</p>}

              {post.attachment && <Attachment item={post} post />}
              {!post.attachment && post.imageUrl && (
                <img className="post-card__image" src={post.imageUrl} alt="" />
              )}

              <footer className="post-card__actions">
                <button
                  type="button"
                  className={`post-card__like${liked ? ' post-card__like_active' : ''}`}
                  onClick={() => toggleLike(post)}
                  disabled={likePending === post.id}
                >
                  {liked ? '♥' : '♡'} {post.likes?.length ?? 0}
                </button>

                <div className="post-card__buttons">
                  <button
                    type="button"
                    className="post-card__comments-toggle"
                    onClick={() => toggleComments(post.id)}
                  >
                    {commentsOpen ? 'Скрыть комментарии' : 'Комментарии'}
                  </button>

                  {isOwn && (
                    <button
                      type="button"
                      className="post-card__delete"
                      onClick={() => deletePost(post)}
                      disabled={deletingId === post.id}
                    >
                      {deletingId === post.id ? 'Удаляем...' : 'Удалить'}
                    </button>
                  )}
                </div>
              </footer>

              {commentsOpen && (
                <PostComments postId={post.id} currentUser={currentUser} />
              )}
            </article>
          );
        })}

      {!loading && total > PAGE_SIZE && (
        <div className="pagination">
          <button
            type="button"
            className="btn-friend btn-friend_secondary"
            disabled={page <= 1}
            onClick={() => changePage(page - 1)}
          >
            Назад
          </button>
          <span className="card__empty">
            Страница {page} из {pagesCount}
          </span>
          <button
            type="button"
            className="btn-friend btn-friend_secondary"
            disabled={page >= pagesCount}
            onClick={() => changePage(page + 1)}
          >
            Вперёд
          </button>
        </div>
      )}

      {selectedUserId && (
        <PublicProfileModal
          userId={selectedUserId}
          onClose={() => setSelectedUserId(null)}
        />
      )}
    </div>
  );
}

export default FeedPage;
