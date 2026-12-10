using Microsoft.AspNetCore.Mvc;
using Npgsql;
using NpgsqlTypes;
using WiremitTransfers.Api.Models;

namespace WiremitTransfers.Api.Controllers;

[ApiController]
[Route("transfers")]
public class TransfersController(IConfiguration configuration) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateTransfer(CreateTransferRequest request)
    {
        if (request.CustomerId is null || request.CustomerId <= 0 ||
            request.RecipientId is null || request.RecipientId <= 0 ||
            request.Amount is null || request.Amount < 10 || request.Amount > 1000)
        {
            return BadRequest(new { error = "Provide a customer, a recipient and an amount between 10 and 1000." });
        }

        decimal amount = request.Amount.Value;
        if (decimal.Round(amount, 2) != amount)
        {
            return BadRequest(new { error = "The amount must have no more than two decimal places." });
        }

        string? idempotencyKey = null;
        if (Request.Headers.TryGetValue("Idempotency-Key", out var keyValues))
        {
            if (keyValues.Count != 1 || string.IsNullOrWhiteSpace(keyValues[0]))
            {
                return BadRequest(new { error = "Provide one non-empty Idempotency-Key." });
            }

            idempotencyKey = keyValues[0]!.Trim();
            if (idempotencyKey.Length > 100)
            {
                return BadRequest(new { error = "The Idempotency-Key must be at most 100 characters." });
            }
        }

        string? connectionString = configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return StatusCode(503, new { error = "Database connection is not configured." });
        }

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        await using var customerCommand = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM customers WHERE id = @customerId)", connection);
        customerCommand.Parameters.AddWithValue("customerId", request.CustomerId.Value);
        bool customerExists = (bool)(await customerCommand.ExecuteScalarAsync())!;

        if (!customerExists)
        {
            return BadRequest(new { error = "Customer does not exist." });
        }

        await using var recipientCommand = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM recipients WHERE id = @recipientId AND customer_id = @customerId)",
            connection);
        recipientCommand.Parameters.AddWithValue("recipientId", request.RecipientId.Value);
        recipientCommand.Parameters.AddWithValue("customerId", request.CustomerId.Value);
        bool recipientBelongsToCustomer = (bool)(await recipientCommand.ExecuteScalarAsync())!;

        if (!recipientBelongsToCustomer)
        {
            return BadRequest(new { error = "Recipient does not belong to this customer." });
        }

        decimal fee = FeeCalculator.Calculate(amount);
        decimal total = amount + fee;

        await using var insertCommand = new NpgsqlCommand(
            @"INSERT INTO transfers (customer_id, recipient_id, amount, fee, total, status, idempotency_key)
              VALUES (@customerId, @recipientId, @amount, @fee, @total, 'PENDING', @idempotencyKey)
              ON CONFLICT (idempotency_key) DO NOTHING
              RETURNING id, customer_id, recipient_id, amount, fee, total, status, created_at", connection);
        insertCommand.Parameters.AddWithValue("customerId", request.CustomerId.Value);
        insertCommand.Parameters.AddWithValue("recipientId", request.RecipientId.Value);
        insertCommand.Parameters.AddWithValue("amount", amount);
        insertCommand.Parameters.AddWithValue("fee", fee);
        insertCommand.Parameters.AddWithValue("total", total);
        insertCommand.Parameters.AddWithValue("idempotencyKey", NpgsqlDbType.Varchar,
            (object?)idempotencyKey ?? DBNull.Value);

        await using (var reader = await insertCommand.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                Transfer transfer = TransferReader.Read(reader);
                return Created($"/transfers/{transfer.Id}", transfer);
            }
        }

        await using var existingCommand = new NpgsqlCommand(
            @"SELECT id, customer_id, recipient_id, amount, fee, total, status, created_at
              FROM transfers WHERE idempotency_key = @idempotencyKey", connection);
        existingCommand.Parameters.AddWithValue("idempotencyKey", idempotencyKey!);
        await using var existingReader = await existingCommand.ExecuteReaderAsync();
        if (!await existingReader.ReadAsync())
        {
            return StatusCode(500, new { error = "Could not find the existing transfer." });
        }

        Transfer existing = TransferReader.Read(existingReader);
        if (existing.CustomerId != request.CustomerId.Value ||
            existing.RecipientId != request.RecipientId.Value || existing.Amount != amount)
        {
            return Conflict(new { error = "This Idempotency-Key was already used for a different transfer." });
        }

        // Replay the original creation response, even if the transfer was later cancelled.
        Response.Headers["Idempotency-Replayed"] = "true";
        Transfer original = existing with { Status = "PENDING" };
        return Created($"/transfers/{original.Id}", original);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetTransfer(int id)
    {
        string? connectionString = configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return StatusCode(503, new { error = "Database connection is not configured." });
        }

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            @"SELECT id, customer_id, recipient_id, amount, fee, total, status, created_at
              FROM transfers WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return NotFound();
        }

        return Ok(TransferReader.Read(reader));
    }

    [HttpPatch("{id:int}/cancel")]
    public async Task<IActionResult> CancelTransfer(int id)
    {
        string? connectionString = configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return StatusCode(503, new { error = "Database connection is not configured." });
        }

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            @"UPDATE transfers SET status = 'CANCELLED'
              WHERE id = @id AND status = 'PENDING'
              RETURNING id, customer_id, recipient_id, amount, fee, total, status, created_at", connection);
        command.Parameters.AddWithValue("id", id);

        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                return Ok(TransferReader.Read(reader));
            }
        }

        await using var existsCommand = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM transfers WHERE id = @id)", connection);
        existsCommand.Parameters.AddWithValue("id", id);
        bool transferExists = (bool)(await existsCommand.ExecuteScalarAsync())!;

        if (!transferExists)
        {
            return NotFound();
        }

        return Conflict(new { error = "Only pending transfers can be cancelled." });
    }
}
