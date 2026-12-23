# React и Vite

Установите зависимости через `npm ci` и запустите `npm run dev`.
Vite проксирует `/api` и `/hubs` на монолит по адресу http://localhost:5080.
[Общий клиент](src/api/client.js) использует `VITE_API_URL` и определяет адрес SignalR
по тому же серверу. Для Android предусмотрен файл `.env.android`.

Для проверки кода выполните `npm run lint`, для сборки веб-версии — `npm run build`.
В Docker собранные файлы из `dist` раздаёт ASP.NET Core.
[Запуск и настройки](../README-MONOLITH.md)
