import './UserAvatar.css';
import { getFullName, getInitials } from '../utils/user';
import { resolveAvatarUrl } from '../api/client';

// Аватар пользователя: картинка или инициалы, если изображения нет.
function UserAvatar({ user }) {
  return (
    <div className="user-avatar">
      {user.avatarUrl ? (
        <img src={resolveAvatarUrl(user.avatarUrl)} alt={getFullName(user)} />
      ) : (
        getInitials(user)
      )}
    </div>
  );
}

export default UserAvatar;
