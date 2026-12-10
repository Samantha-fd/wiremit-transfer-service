namespace WiremitTransfers.Api.Models;

public class CreateTransferRequest
{
    public int? CustomerId { get; set; }
    public int? RecipientId { get; set; }
    public decimal? Amount { get; set; }
}
