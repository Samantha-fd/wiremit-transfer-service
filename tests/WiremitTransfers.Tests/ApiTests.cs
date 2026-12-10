using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;

namespace WiremitTransfers.Tests;

public class ApiTests
{
    private static WebApplicationFactory<Program> CreateApp()
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Database"] = ""
                })));
    }

    [Fact]
    public async Task CreateTransfer_AmountBelowMinimum_ReturnsBadRequest()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();

        var response = await client.PostAsJsonAsync("/transfers", new
        {
            customerId = 1,
            recipientId = 1,
            amount = 9.00m
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetTransfers_InvalidStatus_ReturnsBadRequest()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();

        var response = await client.GetAsync("/customers/1/transfers?status=INVALID");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Health_WithoutDatabaseSettings_ReturnsServiceUnavailable()
    {
        using var app = CreateApp();
        using var client = app.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
