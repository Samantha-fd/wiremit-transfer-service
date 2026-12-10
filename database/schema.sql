CREATE TABLE customers (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name TEXT NOT NULL
);

CREATE TABLE recipients (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    customer_id INTEGER NOT NULL REFERENCES customers(id),
    name TEXT NOT NULL,
    UNIQUE (customer_id, id)
);

CREATE TABLE transfers (
    id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    customer_id INTEGER NOT NULL REFERENCES customers(id),
    recipient_id INTEGER NOT NULL,
    amount NUMERIC(10, 2) NOT NULL CHECK (amount BETWEEN 10 AND 1000),
    fee NUMERIC(10, 2) NOT NULL CHECK (fee >= 2),
    total NUMERIC(10, 2) NOT NULL CHECK (total = amount + fee),
    status TEXT NOT NULL CHECK (status IN ('PENDING', 'PAID', 'FAILED', 'CANCELLED')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    idempotency_key VARCHAR(100),
    FOREIGN KEY (customer_id, recipient_id) REFERENCES recipients(customer_id, id)
);

CREATE UNIQUE INDEX transfers_idempotency_key_idx ON transfers (idempotency_key);
