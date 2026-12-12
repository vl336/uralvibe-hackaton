CREATE TABLE access_roles (
    code varchar(64) PRIMARY KEY,
    name varchar(160) NOT NULL,
    permissions text[] NOT NULL DEFAULT '{}',
    data_grants jsonb NOT NULL DEFAULT '[]'::jsonb
        CHECK (jsonb_typeof(data_grants) = 'array')
);

CREATE TABLE user_role_assignments (
    user_id uuid NOT NULL REFERENCES user_accounts(id) ON DELETE CASCADE,
    role_code varchar(64) NOT NULL REFERENCES access_roles(code) ON DELETE CASCADE,
    all_organizations boolean NOT NULL DEFAULT false,
    organization_scopes jsonb NOT NULL DEFAULT '[]'::jsonb
        CHECK (jsonb_typeof(organization_scopes) = 'array'),
    PRIMARY KEY (user_id, role_code),
    CHECK (
        (all_organizations AND jsonb_array_length(organization_scopes) = 0)
        OR (NOT all_organizations AND jsonb_array_length(organization_scopes) > 0)
    )
);

INSERT INTO access_roles (code, name) VALUES
    ('HR_ANALYST', 'HR-аналитик'),
    ('MANAGER', 'Руководитель'),
    ('RECRUITER', 'Рекрутер');
