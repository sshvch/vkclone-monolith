import { useEffect, useRef, useState } from 'react';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { api, CHAT_HUB_URL, fileBody, getErrorMessage, tokenStorage } from '../api/client';

function append(messages, message) {
  return messages.some(item => item.id === message.id) ? messages : [...messages, message];
}

export function useChat(peerId, setError) {
  const hub = useRef(null);
  const [connectionState, setConnectionState] = useState('connecting');
  const [history, setHistory] = useState(null);

  useEffect(() => {
    const connection = new HubConnectionBuilder()
      .withUrl(CHAT_HUB_URL, { accessTokenFactory: () => tokenStorage.get() ?? '' })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();
    hub.current = connection;
    const status = value => {
      if (hub.current === connection) setConnectionState(value);
    };
    connection.onreconnecting(() => status('connecting'));
    connection.onreconnected(() => status('connected'));
    connection.onclose(() => status('disconnected'));
    connection.start().then(() => status('connected')).catch(err => {
      if (hub.current !== connection) return;
      status('disconnected');
      setError(getErrorMessage(err, 'Не удалось подключиться к чату'));
    });
    return () => {
      hub.current = null;
      connection.stop();
    };
  }, [setError]);

  // При смене диалога и после переподключения перечитываем историю.
  const connected = connectionState === 'connected';
  useEffect(() => {
    if (!peerId) return;
    const connection = hub.current;
    const controller = new AbortController();
    const receive = message => {
      if (message.fromUserId !== peerId && message.toUserId !== peerId) return;
      setHistory(prev => ({
        peerId,
        items: append(prev?.peerId === peerId ? prev.items : [], message),
      }));
    };
    connection.on('ReceiveMessage', receive);
    api.get(`/messages/${peerId}`, { signal: controller.signal })
      .then(({ data }) => {
        // Не теряем сообщения, пришедшие между запросом и ответом сервера.
        setHistory(prev => {
          const live = prev?.peerId === peerId ? prev.items : [];
          const ids = new Set(data.map(item => item.id));
          const last = data.at(-1)?.createdAt;
          const pending = live.filter(m => !ids.has(m.id) && (!last || m.createdAt >= last));
          return { peerId, items: [...data, ...pending] };
        });
      })
      .catch(err => {
        if (controller.signal.aborted) return;
        setHistory(prev => prev?.peerId === peerId ? prev : { peerId, items: [] });
        setError(getErrorMessage(err, 'Не удалось загрузить переписку'));
      });
    return () => {
      connection.off('ReceiveMessage', receive);
      controller.abort();
    };
  }, [peerId, connected, setError]);

  async function send(text, file) {
    if (!file) return hub.current.invoke('SendMessage', peerId, text);
    const { data } = await api.post(`/messages/${peerId}/file`, fileBody(file, text));
    setHistory(prev => prev?.peerId === peerId ? { peerId, items: append(prev.items, data) } : prev);
  }

  const loaded = history && history.peerId === peerId;
  return { messages: loaded ? history.items : [], loadingHistory: !!peerId && !loaded, connectionState, send };
}
