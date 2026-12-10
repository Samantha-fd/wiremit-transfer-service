-- Apply once to a database created before idempotency was added.
ALTER TABLE transfers ADD COLUMN IF NOT EXISTS idempotency_key VARCHAR(100);
CREATE UNIQUE INDEX IF NOT EXISTS transfers_idempotency_key_idx ON transfers (idempotency_key);
