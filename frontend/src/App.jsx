import { useNotifications } from './hooks/useNotifications';
import { useCallback, useEffect, useState } from 'react';
import AuthPage from './pages/AuthPage';
import ProfilePage from './pages/ProfilePage';
import FeedPage from './pages/FeedPage';
import FriendsPage from './pages/FriendsPage';
import NotificationsPage from './pages/NotificationsPage';
import ChatPage from './pages/ChatPage';
import Layout from './components/Layout';
import { api, getErrorMessage, tokenStorage, UNAUTHORIZED_EVENT } from './api/client';
import './App.css';

// Корневой компонент: решает, показать вход или основной интерфейс.
function App() {
  // Токен авторизации, при старте берём сохранённый.
  const [token, setToken] = useState(() => tokenStorage.get());
  const logout = useCallback(() => {
    tokenStorage.clear();
    setToken(null);
  }, []);

  useEffect(() => {
    window.addEventListener(UNAUTHORIZED_EVENT, logout);
    return () => window.removeEventListener(UNAUTHORIZED_EVENT, logout);
  }, [logout]);

  if (!token) {
    return <AuthPage onAuthorized={value => {
      tokenStorage.save(value);
      setToken(value);
    }} />;
  }
  return <Session onLogout={logout} />;
}

function Session({ onLogout }) {
  const [user, setUser] = useState(null);
  const [view, setView] = useState('profile');
  const { unreadCount, ...notifications } = useNotifications(view === 'notifications');
  const [isLoading, setIsLoading] = useState(true);
  const [isRefreshing, setIsRefreshing] = useState(false);
  const [error, setError] = useState('');

  const loadProfile = useCallback(signal =>
    api.get('/users/profile', { signal })
      .then(({ data }) => {
        setUser(data);
        setError('');
      })
      .catch(err => {
        if (!signal?.aborted) setError(getErrorMessage(err, 'Не удалось загрузить профиль'));
      })
      .finally(() => {
        if (signal?.aborted) return;
        setIsLoading(false);
        setIsRefreshing(false);
      }), []);

  const refreshProfile = () => {
    setIsRefreshing(true);
    return loadProfile();
  };

  useEffect(() => {
    const controller = new AbortController();
    loadProfile(controller.signal);
    return () => controller.abort();
  }, [loadProfile]);

  // Профиль не загрузился — показываем ошибку с повтором.
  if (error && !user && !isLoading) {
    return (
      <div className="centered-screen">
        <div className="message error">{error}</div>
        <div className="screen-actions">
          <button type="button" className="btn-primary" onClick={() => { setIsLoading(true); loadProfile(); }}>
            Повторить
          </button>
          <button type="button" className="btn-link" onClick={onLogout}>
            Выйти
          </button>
        </div>
      </div>
    );
  }

  // Пока профиль грузится — показываем экран загрузки.
  if (isLoading || !user) {
    return (
      <div className="centered-screen">
        <div className="loader" />
        <p>Загружаем профиль...</p>
      </div>
    );
  }

  return (
    <Layout
      user={user}
      activeView={view}
      onNavigate={setView}
      onLogout={onLogout}
      friendsCount={user.friendsCount ?? 0}
      unreadCount={unreadCount}
    >
      {error && <div className="message error">{error}</div>}
      {view === 'profile' && (
        <ProfilePage user={user} onRefresh={refreshProfile} refreshing={isRefreshing} />
      )}

      {view === 'feed' && <FeedPage currentUser={user} />}

      {view === 'friends' && <FriendsPage onFriendsChanged={refreshProfile} />}

      {view === 'notifications' && <NotificationsPage {...notifications} refreshProfile={refreshProfile} />}

      {view === 'chat' && <ChatPage currentUser={user} />}
    </Layout>
  );
}

export default App;
