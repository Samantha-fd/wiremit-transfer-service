using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace WiremitTransfers.Api.Controllers;

[ApiController]
public class HealthController(IConfiguration configuration) : ControllerBase
{
    [HttpGet("/health")]
    public async Task<IActionResult> GetHealth()
    {
        string? connectionString = configuration.GetConnectionString("Database");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return StatusCode(503, new { error = "Database connection is not configured." });
        }

        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync();
            return Ok(new { status = "ok" });
        }
        catch (NpgsqlException)
        {
            return StatusCode(503, new { error = "Database is unavailable." });
        }
        catch (TimeoutException)
        {
            return StatusCode(503, new { error = "Database is unavailable." });
        }
    }
}
