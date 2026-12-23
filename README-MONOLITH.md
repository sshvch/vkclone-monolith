# VK Clone — монолит на PostgreSQL

ASP.NET Core 10 обслуживает React, REST API и SignalR на одном адресе.
Приложение использует PostgreSQL через Npgsql и Dapper. При запуске оно создаёт
таблицы и индексы из [schema.sql](backend/Shared/schema.sql).
Пользователю базы нужны права на создание таблиц в выбранной схеме.

## Вложения

- В чате можно отправить один файл до 100 МБ (фото до 25 МБ) с подписью или без неё. Скачать его могут только участники диалога.
- В ленте можно опубликовать JPEG, PNG, WebP или GIF до 25 МБ, в том числе без текста.
- Новые аватары до 5 МБ доступны по публичному адресу со случайным идентификатором.
- Бинарные данные находятся в столбцах `bytea` таблиц `messages`, `posts` и `users`.
  Списки сообщений и постов возвращают только метаданные. Старые URL изображений остаются рабочими, пока доступны источники.

## Запуск в Docker

```bash
docker compose up --build
```

Открыть: <http://localhost:8080>

По умолчанию локальная база доступна на `127.0.0.1:5432`. Если порт занят,
задайте `POSTGRES_HOST_PORT=5433`. Приложение в Compose использует внутренний порт 5432.
Данные находятся в томе `postgres_data`.
Перед первым запуском вне локальной разработки установите собственные
`POSTGRES_PASSWORD` и `JWT_KEY`. Не используйте значения по умолчанию в продакшене.

## Локальная разработка

1. Поднять только PostgreSQL:

```bash
docker compose up -d postgres
```

2. Для базы с нестандартным портом или паролем задайте `ConnectionStrings__Postgres`.
Например, для порта 55432 и стандартной локальной роли выполните
`export ConnectionStrings__Postgres="Host=localhost;Port=55432;Database=vkclone;Username=vkclone;Password=vkclone"`.
Запустите монолит на порту 5080.

```bash
ASPNETCORE_URLS=http://localhost:5080 \
  dotnet run --project backend/VkClone.csproj
```

3. Запустить Vite на 5173:

```bash
cd frontend
npm ci
npm run dev
```

Vite проксирует `/api` и `/hubs` на `http://localhost:5080`,
поэтому фронтенд и в dev-режиме ходит на относительные URL.

## Android-приложение

В каталоге `frontend` выполните `npm run build:android` и `npx cap copy android`.
Файл `.env.android` задаёт общий адрес API `http://localhost:5080/api`.
Для Docker пробросьте порт через `adb reverse tcp:5080 tcp:8080`.
Для локального запуска через .NET используйте `adb reverse tcp:5080 tcp:5080`.

## Маршруты

| Путь | Модуль |
|---|---|
| `/api/auth/*` | регистрация, вход, текущий пользователь |
| `/api/users/*` | профиль, поиск, друзья, заявки, аватарки |
| `/api/posts/*` | посты, лента, лайки |
| `/api/comments/*` | комментарии |
| `/api/messages/*` | история и вложения чата |
| `/hubs/chat` | SignalR-чат |
| `/api/notifications/count` | число непрочитанных заявок и лайков |
| `/health` | health-check PostgreSQL |
| `/swagger` | Swagger в Development |

## Подключение базы и Render

В настройках окружения задайте `ConnectionStrings__Postgres` в формате Npgsql.
Для Render укажите адрес и реквизиты вашей базы в секрете из `render.yaml`.

```text
Host=HOST;Port=5432;Database=DATABASE;Username=USER;Password=PASSWORD;SSL Mode=Require
```

## Перенос из прежней MongoDB монолита

Для чистой установки этот шаг не нужен. Перед переносом остановите запись в старую
базу и сделайте резервную копию. Не удаляйте старый том MongoDB.
Создайте пустую целевую базу и укажите её в `PGHOST`, `PGPORT`, `PGDATABASE`,
`PGUSER` и файле `.pgpass`. В `MONGO_URI` укажите адрес старой MongoDB с базой vkclone.
Из корня проекта выполните команды с установленными `mongoexport` и `psql`.

```bash
(
  set -eu
  root="$PWD"
  psql -X -v ON_ERROR_STOP=1 -f backend/Shared/schema.sql
  export_dir="$(mktemp -d)"
  echo "$export_dir"
  cd "$export_dir"
  for collection in auth_users users friendships posts comments messages; do
    mongoexport --uri="$MONGO_URI" --collection="$collection" --out="$collection.json"
  done
  psql -X -f "$root/scripts/import-mongo.sql"
)
```

Импорт выполняется одной транзакцией. При конфликте идентификаторов или ошибке
данных транзакция откатывается. Сверьте количество строк, вход в аккаунт и историю
сообщений. Защитите временный каталог с экспортом, он содержит личные данные и хеши паролей.
Скрипт не скачивает внешние изображения. Аватары из старого файлового тома нужно загрузить заново через профиль.

## Интеграционная проверка

Используйте отдельную тестовую PostgreSQL и укажите её в `ConnectionStrings__Postgres`.
Запустите `dotnet run --project backend/VkClone.csproj --no-launch-profile --urls http://127.0.0.1:51879`.
После установки npm-зависимостей фронтенда в другом терминале из корня проекта выполните
`node tests/uploads.mjs`. Тест создаёт три аккаунта, переписку, посты и комментарий.
