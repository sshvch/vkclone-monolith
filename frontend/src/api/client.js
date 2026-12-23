import axios from 'axios';

const baseURL = import.meta.env.VITE_API_URL || '/api';
const origin = baseURL.replace(/\/api\/?$/, '');
export const CHAT_HUB_URL = `${origin || window.location.origin}/hubs/chat`;

export function resolveAvatarUrl(url) {
  if (!url) return '';
  return url.startsWith('/') ? `${origin}${url}` : url;
}

// Хранилище токена авторизации в localStorage.
export const tokenStorage = {
  get: () => localStorage.getItem('token'),
  save: (token) => localStorage.setItem('token', token),
  clear: () => localStorage.removeItem('token'),
};

// Подставляет токен в заголовок Authorization, если он есть.
function addAuthHeader(config) {
  const token = tokenStorage.get();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
}

// Событие, которым сообщаем приложению об истёкшей сессии.
export const UNAUTHORIZED_EVENT = 'vkclone:unauthorized';

export const api = axios.create({ baseURL });
api.interceptors.request.use(addAuthHeader);
api.interceptors.response.use(
  response => response,
  error => {
    if (error.response?.status === 401 && error.config?.url !== '/auth/login') {
      window.dispatchEvent(new Event(UNAUTHORIZED_EVENT));
    }
    return Promise.reject(error);
  },
);

// Достаёт текст ошибки из ответа сервера или подставляет запасной вариант.
export function getErrorMessage(error, fallback = 'Что-то пошло не так') {
  const data = error?.response?.data;
  return data?.detail || data?.message || error?.message || fallback;
}

export function fileBody(file, text) {
  const body = new FormData();
  body.append('file', file);
  body.append('text', text.trim());
  return body;
}

