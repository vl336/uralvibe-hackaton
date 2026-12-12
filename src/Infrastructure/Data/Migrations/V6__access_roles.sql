ALTER TABLE user_accounts DROP CONSTRAINT user_accounts_role_check;
UPDATE user_accounts
SET role = CASE role
    WHEN 'user' THEN 'MEMBER'
    WHEN 'admin' THEN 'ADMIN'
    ELSE role
END;
ALTER TABLE user_accounts ALTER COLUMN role SET DEFAULT 'MEMBER';
ALTER TABLE user_accounts ADD CONSTRAINT user_accounts_role_check
    CHECK (role IN ('HR', 'MANAGER', 'ADMIN', 'MEMBER'));

CREATE TABLE access_roles (
    code varchar(64) PRIMARY KEY,
    name varchar(160) NOT NULL,
    permissions text[] NOT NULL DEFAULT '{}',
    data_grants jsonb NOT NULL DEFAULT '[]'::jsonb
        CHECK (jsonb_typeof(data_grants) = 'array')
);

CREATE TABLE user_role_scopes (
    user_id uuid PRIMARY KEY REFERENCES user_accounts(id) ON DELETE CASCADE,
    all_organizations boolean NOT NULL DEFAULT false,
    organization_scopes jsonb NOT NULL DEFAULT '[]'::jsonb
        CHECK (jsonb_typeof(organization_scopes) = 'array'),
    CHECK (NOT all_organizations OR jsonb_array_length(organization_scopes) = 0)
);

INSERT INTO access_roles (code, name, permissions) VALUES
    ('ADMIN', 'Администратор', ARRAY['access.roles.manage']),
    ('HR', 'HR', ARRAY['analytics.execute']),
    ('MANAGER', 'Руководитель', ARRAY['analytics.execute']),
    ('MEMBER', 'Участник', '{}');
