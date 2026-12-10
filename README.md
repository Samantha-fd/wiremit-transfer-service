# Wiremit Transfer Service

A small ASP.NET Core API for creating, viewing and cancelling USD transfers. It uses PostgreSQL and C# decimal arithmetic.

## Start the service

Install Docker Desktop and Docker Compose. From this directory, copy `.env.example` to `.env` and choose a local-only password:

```powershell
Copy-Item .env.example .env
docker compose up --build
```

Once Docker is running, open the [transfer demo page](http://localhost:8080) on your computer. This local link works only while the application is running. The API is available at the same address. The database scripts run automatically when the database volume is first created; restarting an existing volume does not reload sample data. To stop the service, press Ctrl+C and run `docker compose down`.

The page can create transfers, show a customer's history and cancel pending transfers. The status filter updates the history automatically; the page shows up to eight transfers at a time. It uses the same API as the terminal: select the customer and click **Refresh** to see changes made from either place. This is a demonstration using fictional data; it does not process real payments.

The page's HTML, CSS and JavaScript are in `src/WiremitTransfers.Api/wwwroot/frontend`. The API serves these files, so no separate frontend server is needed.

If you already ran a version from before idempotency was added, update the existing database before starting the new API:

```powershell
docker compose up -d database
Get-Content database/migrations/001_add_idempotency.sql | docker compose exec -T database sh -c 'psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB"'
docker compose up --build -d
```

This adds a column and index without deleting existing transfers. A newly created database already has them.

## Run tests

Install the .NET 10 SDK, then run:

```powershell
dotnet test WiremitTransfers.sln
```

GitHub Actions also starts a fresh database and runs the database-backed idempotency checks in `tests/integration/idempotency.test.mjs`.

## API endpoints

- `GET /health` checks the database connection.
- `POST /transfers` accepts JSON such as `{"customerId":1,"recipientId":1,"amount":100.00}`.
- `GET /transfers/{id}` retrieves one transfer.
- `PATCH /transfers/{id}/cancel` cancels a pending transfer.
- `GET /customers/{id}/transfers?status=PENDING` lists transfers; the status filter is optional.

### Avoiding duplicate requests

`POST /transfers` accepts an optional `Idempotency-Key` header of up to 100 characters. Generate a new unique key for each new transfer. If a response is lost, retry the same request with the same key and values. The API returns the original creation response and adds `Idempotency-Replayed: true` instead of creating another transfer. Reusing a key for different valid transfer details returns HTTP 409.

For example, in PowerShell:

```powershell
$key = [guid]::NewGuid().ToString()
$body = @{ customerId = 1; recipientId = 1; amount = 100.00 } | ConvertTo-Json
Invoke-WebRequest -Method Post -Uri http://localhost:8080/transfers -ContentType "application/json" -Headers @{ "Idempotency-Key" = $key } -Body $body
# Retry the same command with the same $key and $body if needed.
```

The key is optional for compatibility. Requests without one, or requests with different keys, are treated as new transfers. Keys are kept in the database for this demo and are not scoped to signed-in users. A replay returns the original `PENDING` creation response; use `GET /transfers/{id}` for the current status. The demo page reuses its key when retrying an unchanged request in the same page session, but not after a reload.

The sample data uses fictional names. Customer 1 owns recipients 1 and 2; customer 2 owns recipients 3 and 4. Customer 3 has no transfers.

## Database relationships

```mermaid
erDiagram
    CUSTOMERS ||--o{ RECIPIENTS : saves
    CUSTOMERS ||--o{ TRANSFERS : sends
    RECIPIENTS ||--o{ TRANSFERS : receives
```

Each recipient belongs to one customer. Each transfer refers to one customer and one of that customer's recipients. A customer can have no transfers.

## SQL queries

`database/queries.sql` contains the three requested queries. With the containers running, execute them in PowerShell:

```powershell
Get-Content database/queries.sql | docker compose exec -T database sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'
```

## Decisions and assumptions

The focus is backend engineering: validation, a reusable fee calculation and automated tests.

I used C# and ASP.NET Core to build a controller-based API. C#'s `decimal` type supports accurate decimal calculations for monetary amounts. PostgreSQL provides the relational database and constraints, including recipient ownership. Npgsql runs parameterised SQL, and xUnit tests the fee calculation and API behaviour.

- Wiremit specifies amounts from USD 10.00 to USD 1,000.00 inclusive and a fee of 3% with a USD 2.00 minimum.
- We assume amounts may have at most two decimal places and fees are rounded to cents with midpoint ties away from zero.
- The monthly query uses Harare time and includes all transfer statuses. It is not a report of completed payments or realised revenue.
- Unknown customers have an empty transfer history. Status filters use the uppercase status names.
- Database initialisation scripts run only on a new database volume.

## AI assistance

I used OpenAI Codex for implementation and testing.

## Limitations and next steps

This is a prototype: it does not authenticate customers, process payments or maintain a financial ledger. The optional key prevents duplicate retries only when clients reuse it. Add authentication and authorisation, per-customer key scoping and expiry, monitoring and audit records before considering a production system. Expand database-backed tests to cover more transfer flows.
