using Microsoft.AspNetCore.Mvc;
using Npgsql;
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
            @"INSERT INTO transfers (customer_id, recipient_id, amount, fee, total, status)
              VALUES (@customerId, @recipientId, @amount, @fee, @total, 'PENDING')
              RETURNING id, created_at", connection);
        insertCommand.Parameters.AddWithValue("customerId", request.CustomerId.Value);
        insertCommand.Parameters.AddWithValue("recipientId", request.RecipientId.Value);
        insertCommand.Parameters.AddWithValue("amount", amount);
        insertCommand.Parameters.AddWithValue("fee", fee);
        insertCommand.Parameters.AddWithValue("total", total);

        await using var reader = await insertCommand.ExecuteReaderAsync();
        await reader.ReadAsync();
        int transferId = reader.GetInt32(0);
        DateTime createdAt = reader.GetDateTime(1);

        var transfer = new
        {
            id = transferId,
            customerId = request.CustomerId.Value,
            recipientId = request.RecipientId.Value,
            amount,
            fee,
            total,
            status = "PENDING",
            createdAt
        };

        return Created($"/transfers/{transferId}", transfer);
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
