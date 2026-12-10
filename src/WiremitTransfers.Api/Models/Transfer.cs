namespace WiremitTransfers.Api.Models;

public record Transfer(
    int Id,
    int CustomerId,
    int RecipientId,
    decimal Amount,
    decimal Fee,
    decimal Total,
    string Status,
    DateTime CreatedAt);
