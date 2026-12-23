import './NotificationsPage.css';
import { useMemo, useState } from 'react';
import { api, getErrorMessage } from '../api/client';
import { formatDateTime, getFullName } from '../utils/user';
import UserAvatar from '../components/UserAvatar';

function NotificationsPage({ requests, likes, loadError, refresh, refreshProfile }) {
  const items = useMemo(() => [
    ...requests.map(item => ({ ...item, kind: 'request' })),
    ...likes.map(item => ({ ...item, kind: 'like' })),
  ].sort((a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt)), [requests, likes]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [actionId, setActionId] = useState(null);

  const load = async () => {
    setLoading(true);
    setError('');
    try { await refresh(); }
    finally { setLoading(false); }
  };

  const handleAction = async (item, action) => {
    setActionId(item.id);
    setError('');
    try {
      if (item.kind === 'like') {
        await api.post(`/posts/notifications/${item.id}/read`);
      } else {
        await api.post(`/users/me/friend-requests/${item.id}/${action}`);
        if (action === 'accept') refreshProfile();
      }
      await refresh();
    } catch (err) {
      setError(getErrorMessage(err, 'Не удалось обновить уведомление'));
      await refresh();
    } finally {
      setActionId(null);
    }
  };

  return (
    <div>
      <div className="page-head">
        <h1>Уведомления</h1>
        <button
          type="button"
          className="btn-friend btn-friend_secondary"
          onClick={load}
          disabled={loading}
        >
          Обновить
        </button>
      </div>

      {(error || loadError) && <div className="message error">{error || loadError}</div>}

      {loading && <div className="empty-state">Загружаем...</div>}

      {!loading && !loadError && items.length === 0 && (
        <div className="empty-state">Уведомлений пока нет.</div>
      )}

      {!loading && items.length > 0 && (
        <div className="request-list">
          {items.map((item) => {
            const isLike = item.kind === 'like';
            const sender = isLike ? item : item.fromUser;

            return (
              <article key={item.id} className="request-item" data-unread={!item.isRead}>
                <UserAvatar user={sender || {}} />

                <div className="request-item__info">
                  <div className="request-item__name">
                    {isLike && <span className="like-heart" aria-label="Лайк">♥ </span>}
                    {sender ? getFullName(sender) : 'Пользователь'}
                  </div>
                  {isLike && <div className="like-preview">
                    {item.preview ? `Нравится ваша запись «${item.preview}${item.preview.length >= 100 ? '…' : ''}»` : 'Нравится ваша фотография'}
                  </div>}
                  <div className="request-item__date">
                    {!isLike && 'Заявка в друзья · '}{formatDateTime(item.createdAt)}
                    {item.isRead && <span className="badge-read"> · просмотрено</span>}
                  </div>
                </div>

                <div className="request-item__actions">
                  {!isLike && <>
                  <button
                    type="button"
                    className="btn-friend"
                    disabled={actionId === item.id}
                    onClick={() => handleAction(item, 'accept')}
                  >
                    Принять
                  </button>
                  <button
                    type="button"
                    className="btn-friend btn-friend_danger"
                    disabled={actionId === item.id}
                    onClick={() => handleAction(item, 'decline')}
                  >
                    Отклонить
                  </button>
                  </>}
                  {!item.isRead && <button
                    type="button"
                    className="btn-friend btn-friend_secondary"
                    disabled={item.isRead || actionId === item.id}
                    onClick={() => handleAction(item, 'read')}
                  >
                    Просмотрено
                  </button>}
                </div>
              </article>
            );
          })}
        </div>
      )}
    </div>
  );
}

export default NotificationsPage;
