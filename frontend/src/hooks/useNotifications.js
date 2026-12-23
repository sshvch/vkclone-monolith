import { useCallback, useEffect, useRef, useState } from 'react';
import { api } from '../api/client';

const empty = { requests: [], likes: [], unreadCount: 0, loadError: '' };

export function useNotifications(showList) {
  const [state, setState] = useState(empty);
  const pending = useRef(null);

  const refresh = useCallback(async () => {
    pending.current?.abort();
    const controller = new AbortController();
    pending.current = controller;
    const { signal } = controller;
    try {
      if (!showList) {
        const { data } = await api.get('/notifications/count', { signal });
        if (!signal.aborted) setState({ ...empty, unreadCount: data.unreadCount });
        return;
      }

      const [friends, reactions] = await Promise.allSettled([
        api.get('/users/me/friend-requests', { signal }),
        api.get('/posts/notifications', { signal }),
      ]);
      if (signal.aborted) return;
      const complete = friends.status === 'fulfilled' && reactions.status === 'fulfilled';
      setState(prev => {
        const requests = friends.value?.data ?? prev.requests;
        const likes = reactions.value?.data ?? prev.likes;
        return {
          requests, likes,
          unreadCount: complete ? [...requests, ...likes].filter(x => !x.isRead).length : prev.unreadCount,
          loadError: complete ? '' : 'Не удалось загрузить все уведомления',
        };
      });
    } catch {
      // Сохраняем последнее значение счётчика до следующего обновления.
    }
  }, [showList]);

  useEffect(() => {
    const refreshVisible = () => {
      if (!document.hidden) refresh();
    };
    refreshVisible();
    const timer = setInterval(refreshVisible, 30000);
    document.addEventListener('visibilitychange', refreshVisible);
    return () => {
      pending.current?.abort();
      clearInterval(timer);
      document.removeEventListener('visibilitychange', refreshVisible);
    };
  }, [refresh]);

  return { ...state, refresh };
}
