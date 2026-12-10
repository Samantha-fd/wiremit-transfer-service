namespace WiremitTransfers.Api;

public static class FeeCalculator
{
    public static decimal Calculate(decimal amount)
    {
        decimal fee = amount * 0.03m;

        if (fee < 2.00m)
        {
            fee = 2.00m;
        }

        return Math.Round(fee, 2, MidpointRounding.AwayFromZero);
    }
}
