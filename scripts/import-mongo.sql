-- Run psql from the directory containing the six mongoexport JSON Lines files.
\set ON_ERROR_STOP on
BEGIN;
CREATE TEMP TABLE docs (d jsonb) ON COMMIT DROP;
CREATE FUNCTION pg_temp.doc_id(d jsonb) RETURNS text LANGUAGE sql IMMUTABLE AS $$
    SELECT coalesce(d->'_id'->>'$oid',d->>'_id')
$$;
CREATE FUNCTION pg_temp.utc(d jsonb) RETURNS timestamptz LANGUAGE sql AS $$
    SELECT coalesce(d->>'$date',d#>>'{}')::timestamptz
$$;

-- Raw control characters cannot appear in a JSON line, so CSV preserves quotes and backslashes.
\copy docs FROM 'auth_users.json' WITH (FORMAT csv, DELIMITER E'\x01', QUOTE E'\x02')
CREATE TEMP TABLE original_accounts ON COMMIT DROP AS SELECT d FROM docs;
INSERT INTO auth_users(id,email,password_hash,created_at)
SELECT pg_temp.doc_id(d),d->>'email',d->>'password_hash',pg_temp.utc(d->'created_at') FROM docs;
TRUNCATE docs;
\copy docs FROM 'users.json' WITH (FORMAT csv, DELIMITER E'\x01', QUOTE E'\x02')
INSERT INTO users(id,first_name,last_name,city,phone,avatar_url,status,is_deleted)
SELECT pg_temp.doc_id(d),d->>'name',d->>'surname',d->>'city',d->>'phone',d->>'avatar_url',d->>'status',
       coalesce((d->>'is_deleted')::boolean,false) FROM docs;
-- Если аккаунт ещё не входил, создаём профиль из регистрационных данных.
INSERT INTO users(id,first_name,last_name)
SELECT pg_temp.doc_id(d),d->>'name',d->>'surname' FROM original_accounts
ON CONFLICT (id) DO NOTHING;
TRUNCATE docs;
\copy docs FROM 'friendships.json' WITH (FORMAT csv, DELIMITER E'\x01', QUOTE E'\x02')
INSERT INTO friendships(id,user_a,user_b,status,requested_by,is_read,created_at,updated_at)
SELECT pg_temp.doc_id(d),d->>'user_a',d->>'user_b',d->>'status',d->>'requested_by',
       coalesce((d->>'is_read')::boolean,false),pg_temp.utc(d->'created_at'),pg_temp.utc(d->'updated_at') FROM docs;
TRUNCATE docs;
\copy docs FROM 'posts.json' WITH (FORMAT csv, DELIMITER E'\x01', QUOTE E'\x02')
INSERT INTO posts(id,author_id,text,image_url,created_at)
SELECT pg_temp.doc_id(d),d->>'author_id',d->>'text',d->>'image_url',
       pg_temp.utc(d->'created_at') FROM docs;
INSERT INTO likes(post_id,user_id,created_at,is_read)
SELECT pg_temp.doc_id(d),jsonb_array_elements_text(d->'likes'),pg_temp.utc(d->'created_at'),true FROM docs
ON CONFLICT (post_id,user_id) DO NOTHING;
TRUNCATE docs;
\copy docs FROM 'comments.json' WITH (FORMAT csv, DELIMITER E'\x01', QUOTE E'\x02')
INSERT INTO comments(id,post_id,author_id,text,created_at)
SELECT pg_temp.doc_id(d),d->>'post_id',d->>'author_id',d->>'text',pg_temp.utc(d->'created_at') FROM docs;
TRUNCATE docs;
\copy docs FROM 'messages.json' WITH (FORMAT csv, DELIMITER E'\x01', QUOTE E'\x02')
INSERT INTO messages(id,from_user_id,to_user_id,conversation_id,text,created_at)
SELECT pg_temp.doc_id(d),d->>'from_user_id',d->>'to_user_id',d->>'conversation_id',d->>'text',pg_temp.utc(d->'created_at') FROM docs;
COMMIT;
