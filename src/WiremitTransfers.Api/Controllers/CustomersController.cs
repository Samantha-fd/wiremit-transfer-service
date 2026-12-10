using Microsoft.AspNetCore.Mvc;
using Npgsql;
using WiremitTransfers.Api.Models;

namespace WiremitTransfers.Api.Controllers;

[ApiController]
[Route("customers")]
public class CustomersController(IConfiguration configuration) : ControllerBase
{
    [HttpGet("{id:int}/transfers")]
    public async Task<IActionResult> GetTransfers(int id, [FromQuery] string? status)
    {
        string[] allowedStatuses = ["PENDING", "PAID", "FAILED", "CANCELLED"];
        if (status is not null && !allowedStatuses.Contains(status))
        {
            return BadRequest(new { error = "Invalid transfer status." });
        }

        string? connectionString = configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return StatusCode(503, new { error = "Database connection is not configured." });
        }

        string sql = @"SELECT id, customer_id, recipient_id, amount, fee, total, status, created_at
                       FROM transfers WHERE customer_id = @customerId";
        if (status is not null)
        {
            sql += " AND status = @status";
        }
        sql += " ORDER BY created_at DESC, id DESC";

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("customerId", id);
        if (status is not null)
        {
            command.Parameters.AddWithValue("status", status);
        }

        var transfers = new List<Transfer>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            transfers.Add(TransferReader.Read(reader));
        }

        return Ok(transfers);
    }
}
