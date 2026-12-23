import './Layout.css';
import { resolveAvatarUrl } from '../api/client';
import { getFullName, getInitials } from '../utils/user';

// Заголовки страниц в верхней панели по идентификатору раздела.
const TITLES = {
  profile: 'Моя страница',
  feed: 'Лента',
  friends: 'Друзья',
  notifications: 'Уведомления',
  chat: 'Сообщения',
};

const navIcons = {
  profile: 'M16 8a4 4 0 1 1-8 0 4 4 0 1 1 8 0M4 21a8 7 0 0 1 16 0',
  feed: 'M4 3h16v18H4zM8 8h8M8 12h8M8 16h4',
  friends: 'M12 8a3.5 3.5 0 1 1-7 0 3.5 3.5 0 1 1 7 0M2 20a6.5 6 0 0 1 13 0M16 5a3.5 3.5 0 0 1 0 7M17 15q5 0 5 5',
  notifications: 'M5 10a7 7 0 1 1 14 0q0 4 2 7H3q2-3 2-7M10 20q2 3 4 0',
  chat: 'M21 11a9 8 0 0 1-12 8l-6 2 2-6a9 8 0 1 1 16-4ZM8 10h8M8 14h5',
};

// Пункты бокового меню; countKey указывает, какой счётчик показывать.
const NAV_ITEMS = [
  { id: 'profile', label: 'Моя страница' },
  { id: 'feed', label: 'Лента' },
  { id: 'friends', label: 'Друзья', countKey: 'friends' },
  { id: 'notifications', label: 'Уведомления', countKey: 'unread' },
  { id: 'chat', label: 'Сообщения' },
];

// Общий каркас приложения: шапка с пользователем, боковое меню и контент.
function Layout({
  user,
  activeView,
  onNavigate,
  onLogout,
  friendsCount = 0,
  unreadCount = 0,
  children,
}) {
  // Полное имя и счётчики нужны для шапки и пунктов меню.
  const fullName = getFullName(user);

  const counts = { friends: friendsCount, unread: unreadCount };

  return (
    <div className="profile-page">
      <header className="topbar">
        <div className="topbar__inner">
          <div className="topbar__brand">
            <span className="topbar__logo">VK</span>
            <span className="topbar__title">{TITLES[activeView] || 'VK'}</span>
          </div>
          <div className="topbar__user">
            <span className="topbar__name">{fullName}</span>
            <span className="topbar__avatar">
              {user.avatarUrl ? (
                <img src={resolveAvatarUrl(user.avatarUrl)} alt={fullName} />
              ) : (
                getInitials(user)
              )}
            </span>
            <button type="button" className="topbar__logout" onClick={onLogout}>
              Выйти
            </button>
          </div>
        </div>
      </header>

      <main className="profile-main">
        <div className="layout-grid">
          <aside className="side-nav">
            {NAV_ITEMS.map((item) => {
              // Счётчик показываем только у пунктов, где он предусмотрен.
              const count = item.countKey ? counts[item.countKey] : 0;

              return (
                <button
                  key={item.id}
                  type="button"
                  className={`side-nav__item${activeView === item.id ? ' side-nav__item_active' : ''}`}
                  aria-current={activeView === item.id ? 'page' : undefined}
                  onClick={() => onNavigate(item.id)}
                >
                  <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                    <path d={navIcons[item.id]} />
                  </svg>
                  <span className="side-nav__label">{item.label}</span>
                  {count > 0 && <span className="side-nav__count">{count}</span>}
                </button>
              );
            })}
          </aside>

          <div className="layout-content">{children}</div>
        </div>
      </main>
    </div>
  );
}

export default Layout;
