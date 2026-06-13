using Moq;

namespace BusinessLogic.Test;

public class CalculatePriceServiceTest
{
    [Fact]
    public void TestMockedDiscountService_ReturnsPriceWithDiscount()
    {
        // Arrange
        var price = 200;
        var discountProcent = 25;
        var expected = 150;

        // Mocken erstatter den rigtige CalculateDiscountService, så testen ikke afhænger af tilfældige discounts.
        var beregnDiscountServiceMock = new Mock<ICalculateDiscountService>();
        beregnDiscountServiceMock
            .Setup(service => service.CalculateDiscountProcent(price))
            .Returns(discountProcent);

        // System under test får mockens objekt gennem constructoren.
        var service = new CalculatePriceService(beregnDiscountServiceMock.Object);

        // Act
        var actual = service.CalculatePriceWithDiscount(price);

        // Assert
        Assert.Equal(expected, actual);

        // Verify kontrollerer, at CalculatePriceService faktisk bruger the discount service.
        beregnDiscountServiceMock.Verify(
            service => service.CalculateDiscountProcent(price),
            Times.Once);
    }
}