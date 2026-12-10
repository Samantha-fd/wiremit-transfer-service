using WiremitTransfers.Api;

namespace WiremitTransfers.Tests;

public class FeeCalculatorTests
{
    [Theory]
    [InlineData(10.00, 2.00)]
    [InlineData(50.00, 2.00)]
    [InlineData(66.67, 2.00)]
    [InlineData(100.00, 3.00)]
    [InlineData(1000.00, 30.00)]
    [InlineData(75.50, 2.27)]
    public void Calculate_ReturnsExpectedFee(decimal amount, decimal expectedFee)
    {
        decimal actualFee = FeeCalculator.Calculate(amount);

        Assert.Equal(expectedFee, actualFee);
    }
}
