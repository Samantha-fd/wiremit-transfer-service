using Npgsql;

namespace WiremitTransfers.Api.Models;

public static class TransferReader
{
    public static Transfer Read(NpgsqlDataReader reader)
    {
        return new Transfer(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.GetDecimal(3),
            reader.GetDecimal(4),
            reader.GetDecimal(5),
            reader.GetString(6),
            reader.GetDateTime(7));
    }
}
