import './ChatPage.css';
import Attachment, { FilePicker } from '../components/Attachment';
import { useEffect, useRef, useState } from 'react';
import { useChat } from '../hooks/useChat';
import { api, getErrorMessage } from '../api/client';
import { formatTime, getFullName } from '../utils/user';
import UserAvatar from '../components/UserAvatar';

// Подписи для статуса соединения SignalR.
const STATUS_LABELS = {
  connecting: 'подключаемся...',
  connected: 'на связи',
  disconnected: 'нет соединения',
};

// Экран чата: список друзей, переписка и обновления в реальном времени.
function ChatPage({ currentUser }) {
  const [friends, setFriends] = useState([]);
  const [peer, setPeer] = useState(null);
  const [file, setFile] = useState(null);
  const [sending, setSending] = useState(false);
  const [text, setText] = useState('');
  const [loadingFriends, setLoadingFriends] = useState(true);
  const [error, setError] = useState('');
  const { messages, connectionState, loadingHistory, send } = useChat(peer?.id, setError);
  const messagesRef = useRef(null);

  // Загружает друзей и выбирает первого собеседника.
  useEffect(() => {
    let cancelled = false;

    api
      .get('/users/me/friends')
      .then(({ data }) => {
        if (cancelled) return;
        setFriends(data);
        if (data.length > 0) setPeer(data[0]);
      })
      .catch((err) => {
        if (cancelled) return;
        setError(getErrorMessage(err, 'Не удалось загрузить друзей'));
      })
      .finally(() => {
        if (!cancelled) setLoadingFriends(false);
      });

    return () => {
      cancelled = true;
    };
  }, []);

  // Прокручивает переписку вниз при появлении новых сообщений.
  useEffect(() => {
    const element = messagesRef.current;
    if (element) element.scrollTop = element.scrollHeight;
  }, [messages]);

  const sendMessage = async event => {
    event.preventDefault();
    const value = text.trim();
    if (sending || !peer || (!value && !file)) return;
    setSending(true);
    setError('');
    try {
      await send(value, file);
      setText('');
      setFile(null);
    } catch (err) {
      setError(getErrorMessage(err, 'Не удалось отправить сообщение'));
    } finally {
      setSending(false);
    }
  };

  return (
    <div>
      <div className="page-head">
        <h1>Сообщения</h1>

      </div>

      {error && <div className="message error">{error}</div>}

      <div className="chat-layout">
        <aside className="chat-friends">
          <div className="chat-friends__title">Друзья</div>

          {loadingFriends && <p className="card__empty">Загружаем...</p>}

          {!loadingFriends && friends.length === 0 && (
            <p className="card__empty">Сначала добавьте кого-нибудь в друзья.</p>
          )}

          {friends.map((friend) => (
            <button
              key={friend.id}
              type="button"
              className={`chat-friend${peer?.id === friend.id ? ' chat-friend_active' : ''}`}
              disabled={sending}
              onClick={() => {
                if (peer?.id === friend.id) return;
                setFile(null);
                setText('');
                setError('');
                setPeer(friend);
              }}
            >
              <UserAvatar user={friend} />
              <span className="chat-friend__name">{getFullName(friend)}</span>
            </button>
          ))}
        </aside>

        <section className="chat-thread">
          {peer ? (
            <>
              <div className="chat-thread__head">
                <UserAvatar user={peer} /><span>{getFullName(peer)}</span>
                <span className="chat-status">{STATUS_LABELS[connectionState]}</span>
              </div>

              <div className="chat-messages" ref={messagesRef}>
                {loadingHistory && <p className="chat-empty">Загружаем сообщения...</p>}

                {!loadingHistory && messages.length === 0 && (
                  <p className="chat-empty">Сообщений пока нет. Напишите первым.</p>
                )}

                {messages.map((message) => {
                  const own = message.fromUserId === currentUser.id;

                  return (
                    <div
                      key={message.id}
                      className={`chat-bubble${own ? ' chat-bubble_own' : ''}`}
                    >
                      {message.attachment && <Attachment item={message} />}
                      {message.text && <p className="chat-bubble__text">{message.text}</p>}
                      <span className="chat-bubble__time">{formatTime(message.createdAt)}</span>
                    </div>
                  );
                })}
              </div>

              <form className="chat-form" onSubmit={sendMessage}>
                <FilePicker file={file} onChange={setFile} onError={setError} disabled={sending} />
                <input maxLength={2000}
                  type="text"
                  placeholder="Напишите сообщение..."
                  value={text}
                  onChange={(event) => setText(event.target.value)}
                  disabled={sending}
                />
                <button
                  type="submit"
                  disabled={sending || loadingHistory || (!file && (!text.trim() || connectionState !== 'connected'))}
                >
                  {sending ? 'Отправка…' : 'Отправить'}
                </button>
              </form>
            </>
          ) : (
            <p className="chat-empty">Выберите друга, чтобы начать переписку.</p>
          )}
        </section>
      </div>
    </div>
  );
}

export default ChatPage;
