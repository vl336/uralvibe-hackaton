ALTER TABLE user_accounts
    ADD COLUMN IF NOT EXISTS email_confirmed_at timestamptz NULL;

UPDATE user_accounts
SET email_confirmed_at = created_at
WHERE email_confirmed_at IS NULL;

CREATE TABLE IF NOT EXISTS email_confirmation_tokens (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES user_accounts(id) ON DELETE CASCADE,
    token_hash varchar(64) NOT NULL UNIQUE,
    created_at timestamptz NOT NULL,
    expires_at timestamptz NOT NULL,
    used_at timestamptz NULL
);
CREATE INDEX IF NOT EXISTS ix_email_confirmation_tokens_user_active
    ON email_confirmation_tokens(user_id, expires_at)
    WHERE used_at IS NULL;
