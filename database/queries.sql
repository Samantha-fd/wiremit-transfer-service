-- Pending transfers older than one hour, with customer and recipient names.
SELECT t.id, c.name AS customer_name, r.name AS recipient_name, t.amount, t.created_at
FROM transfers t
JOIN customers c ON c.id = t.customer_id
JOIN recipients r ON r.id = t.recipient_id
WHERE t.status = 'PENDING'
  AND t.created_at < CURRENT_TIMESTAMP - INTERVAL '1 hour';

-- This month's totals in Harare time, including all transfer statuses.
SELECT c.id, c.name, SUM(t.amount) AS total_amount, SUM(t.fee) AS total_fees
FROM customers c
JOIN transfers t ON t.customer_id = c.id
WHERE t.created_at >= (date_trunc('month', CURRENT_TIMESTAMP AT TIME ZONE 'Africa/Harare') AT TIME ZONE 'Africa/Harare')
  AND t.created_at < ((date_trunc('month', CURRENT_TIMESTAMP AT TIME ZONE 'Africa/Harare') + INTERVAL '1 month') AT TIME ZONE 'Africa/Harare')
GROUP BY c.id, c.name
ORDER BY total_amount DESC;

-- Customers with no transfers.
SELECT c.id, c.name
FROM customers c
WHERE NOT EXISTS (SELECT 1 FROM transfers t WHERE t.customer_id = c.id);
