BEGIN;
SELECT pg_advisory_xact_lock(41892061);
CREATE TABLE IF NOT EXISTS auth_users (
    id text PRIMARY KEY, email text NOT NULL UNIQUE, password_hash text NOT NULL,
    created_at timestamptz NOT NULL
);
CREATE TABLE IF NOT EXISTS users (
    id text PRIMARY KEY REFERENCES auth_users(id), first_name text NOT NULL, last_name text NOT NULL,
    city text, phone text, avatar_url text, status text,
    is_deleted boolean NOT NULL DEFAULT false
);
CREATE INDEX IF NOT EXISTS users_names ON users(first_name,last_name);
CREATE TABLE IF NOT EXISTS friendships (
    id text PRIMARY KEY, user_a text NOT NULL, user_b text NOT NULL, status text NOT NULL,
    requested_by text NOT NULL, is_read boolean NOT NULL, created_at timestamptz NOT NULL,
    updated_at timestamptz NOT NULL, UNIQUE(user_a,user_b)
);
CREATE INDEX IF NOT EXISTS friendships_b ON friendships(user_b,status);
CREATE TABLE IF NOT EXISTS posts (
    id text PRIMARY KEY, author_id text NOT NULL, text text NOT NULL, image_url text,
    created_at timestamptz NOT NULL,
    name text, image_type text, data bytea
);
CREATE INDEX IF NOT EXISTS posts_time ON posts(created_at DESC);
CREATE TABLE IF NOT EXISTS comments (
    id text PRIMARY KEY, post_id text NOT NULL REFERENCES posts ON DELETE CASCADE,
    author_id text NOT NULL, text text NOT NULL, created_at timestamptz NOT NULL
);
CREATE INDEX IF NOT EXISTS comments_post ON comments(post_id,created_at);
CREATE TABLE IF NOT EXISTS messages (
    id text PRIMARY KEY, from_user_id text NOT NULL, to_user_id text NOT NULL,
    conversation_id text NOT NULL, text text NOT NULL, created_at timestamptz NOT NULL,
    name text, image_type text, data bytea
);
CREATE INDEX IF NOT EXISTS messages_time ON messages(conversation_id,created_at DESC);
-- Однократный переход со старой схемы. Сохраняем имена из профиля после редактирования.
DO $migration$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_attribute WHERE attrelid='auth_users'::regclass
               AND attname='first_name' AND NOT attisdropped) THEN
        INSERT INTO users(id,email,first_name,last_name,created_at)
        SELECT a.id,a.email,a.first_name,a.last_name,a.created_at FROM auth_users a
        WHERE NOT EXISTS (SELECT 1 FROM users u WHERE u.id=a.id);
        ALTER TABLE users ADD CONSTRAINT users_id_fkey FOREIGN KEY (id) REFERENCES auth_users(id);
        ALTER TABLE users DROP COLUMN email, DROP COLUMN created_at;
        ALTER TABLE auth_users DROP COLUMN first_name, DROP COLUMN last_name;
    END IF;
END
$migration$;

ALTER TABLE users ADD COLUMN IF NOT EXISTS avatar_data bytea;
ALTER TABLE users ADD COLUMN IF NOT EXISTS avatar_type text;
CREATE INDEX IF NOT EXISTS avatar_lookup ON users(avatar_url) WHERE avatar_data IS NOT NULL;

CREATE TABLE IF NOT EXISTS likes (
    post_id text REFERENCES posts ON DELETE CASCADE,
    user_id text REFERENCES users ON DELETE CASCADE,
    PRIMARY KEY (post_id,user_id),
    id uuid NOT NULL UNIQUE DEFAULT gen_random_uuid(),
    created_at timestamptz NOT NULL DEFAULT now(),
    is_read boolean NOT NULL DEFAULT false
);
CREATE INDEX IF NOT EXISTS posts_by_author ON posts(author_id);

-- Старые реакции без уведомления считаем просмотренными.
DO $migration$
BEGIN
    IF to_regclass('avatars') IS NOT NULL THEN
        UPDATE users u SET avatar_data=a.data, avatar_type=a.image_type,
            avatar_url='/api/users/avatars/' || a.version
        FROM avatars a WHERE a.user_id=u.id;
        DROP TABLE avatars;
    END IF;
    IF to_regclass('like_notifications') IS NOT NULL THEN
        INSERT INTO likes(post_id,user_id,id,created_at,is_read)
        SELECT post_id,actor_id,id,created_at,is_read FROM like_notifications;
        INSERT INTO likes(post_id,user_id,created_at,is_read)
        SELECT id,unnest(likes),created_at,true FROM posts
        ON CONFLICT (post_id,user_id) DO NOTHING;
        DROP TABLE like_notifications;
        ALTER TABLE posts DROP COLUMN likes;
    END IF;
END
$migration$;
COMMIT;
