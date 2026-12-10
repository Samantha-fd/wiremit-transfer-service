-- All names are fictional. The third customer has no transfers.
INSERT INTO customers (name) VALUES ('Ava Moyo'), ('Tariro Ncube'), ('Tendai Dube');

INSERT INTO recipients (customer_id, name) VALUES
    (1, 'Kuda Maseko'), (1, 'Rudo Sibanda'),
    (2, 'Musa Dube'), (2, 'Nyasha Moyo');

INSERT INTO transfers (customer_id, recipient_id, amount, fee, total, status, created_at) VALUES
    (1, 1, 100, 3, 103, 'PENDING', CURRENT_TIMESTAMP - INTERVAL '2 hours'),
    (1, 2, 50, 2, 52, 'PENDING', CURRENT_TIMESTAMP - INTERVAL '20 minutes'),
    (1, 1, 200, 6, 206, 'PAID', CURRENT_TIMESTAMP - INTERVAL '1 day'),
    (1, 2, 10, 2, 12, 'FAILED', CURRENT_TIMESTAMP - INTERVAL '2 days'),
    (1, 1, 300, 9, 309, 'CANCELLED', CURRENT_TIMESTAMP - INTERVAL '3 days'),
    (2, 3, 1000, 30, 1030, 'PAID', CURRENT_TIMESTAMP - INTERVAL '4 days'),
    (2, 4, 250, 7.50, 257.50, 'PENDING', CURRENT_TIMESTAMP - INTERVAL '3 hours'),
    (2, 3, 75.50, 2.27, 77.77, 'PAID', CURRENT_TIMESTAMP - INTERVAL '1 month'),
    (2, 4, 20, 2, 22, 'FAILED', CURRENT_TIMESTAMP - INTERVAL '2 months'),
    (2, 3, 150, 4.50, 154.50, 'CANCELLED', CURRENT_TIMESTAMP - INTERVAL '10 days');
