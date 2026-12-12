ALTER TABLE analytics_runs
    ADD COLUMN llm_calls integer CHECK (llm_calls >= 0),
    ADD COLUMN input_tokens integer CHECK (input_tokens >= 0),
    ADD COLUMN output_tokens integer CHECK (output_tokens >= 0),
    ADD COLUMN cost numeric CHECK (cost >= 0),
    ADD COLUMN cost_unit varchar(24),
    ADD COLUMN cost_limit numeric CHECK (cost_limit >= 0),
    ADD COLUMN duration_ms bigint CHECK (duration_ms >= 0),
    ADD COLUMN typical_question_id varchar(64);
