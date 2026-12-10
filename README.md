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

## Run tests

Install the .NET 10 SDK, then run:

```powershell
dotnet test WiremitTransfers.sln
```

## API endpoints

- `GET /health` checks the database connection.
- `POST /transfers` accepts JSON such as `{"customerId":1,"recipientId":1,"amount":100.00}`.
- `GET /transfers/{id}` retrieves one transfer.
- `PATCH /transfers/{id}/cancel` cancels a pending transfer.
- `GET /customers/{id}/transfers?status=PENDING` lists transfers; the status filter is optional.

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

The focus is backend engineering: validation, a reusable fee calculation and automated tests. ASP.NET Core provides the HTTP API; Npgsql executes parameterised SQL against PostgreSQL. The database also enforces recipient ownership.

- Wiremit specifies amounts from USD 10.00 to USD 1,000.00 inclusive and a fee of 3% with a USD 2.00 minimum.
- We assume amounts may have at most two decimal places and fees are rounded to cents with midpoint ties away from zero.
- The monthly query uses Harare time and includes all transfer statuses. It is not a report of completed payments or realised revenue.
- Unknown customers have an empty transfer history. Status filters use the uppercase status names.
- Database initialisation scripts run only on a new database volume.

## Limitations and next steps

This is a prototype: it does not authenticate customers, process payments, prevent duplicate requests or maintain a financial ledger. Add authentication and authorisation, idempotency, monitoring and audit records before considering a production system. Add database-backed automated integration tests for successful and failed transfer flows.
