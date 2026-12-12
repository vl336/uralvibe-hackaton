CREATE TABLE user_accounts (
    id uuid PRIMARY KEY,
    email varchar(320) NOT NULL,
    display_name varchar(160) NOT NULL,
    password_hash text NOT NULL,
    role varchar(16) NOT NULL DEFAULT 'user' CHECK (role IN ('user', 'admin')),
    status varchar(16) NOT NULL DEFAULT 'active' CHECK (status IN ('active', 'disabled')),
    created_at timestamptz NOT NULL
);
CREATE UNIQUE INDEX ux_user_accounts_email_lower ON user_accounts (lower(email));

CREATE TABLE refresh_sessions (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES user_accounts(id) ON DELETE CASCADE,
    token_hash varchar(64) NOT NULL UNIQUE,
    created_at timestamptz NOT NULL,
    expires_at timestamptz NOT NULL,
    revoked_at timestamptz NULL,
    replaced_by_session_id uuid NULL REFERENCES refresh_sessions(id) ON DELETE SET NULL
);
CREATE INDEX ix_refresh_sessions_user_expiry ON refresh_sessions(user_id, expires_at);
