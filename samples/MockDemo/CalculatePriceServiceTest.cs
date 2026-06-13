using Moq;

namespace BusinessLogic.Test;

public class CalculatePriceServiceTest
{
    [Fact]
    public void TestMockedDiscountService_ReturnsPriceWithDiscount()
    {
        // Arrange
        var price = 200;
        var discountPercent = 25;
        var expected = 150;

        // The mock replaces the real CalculateDiscountService, so the test does not depend on random discounts.
        var discountServiceMock = new Mock<ICalculateDiscountService>();
        discountServiceMock
            .Setup(service => service.CalculateDiscountPercent(price))
            .Returns(discountPercent);

        // The system under test receives the mock's object through the constructor.
        var service = new CalculatePriceService(discountServiceMock.Object);

        // Act
        var actual = service.CalculatePriceWithDiscount(price);

        // Assert
        Assert.Equal(expected, actual);

        // Verify checks that CalculatePriceService actually uses the discount service.
        discountServiceMock.Verify(
            service => service.CalculateDiscountPercent(price),
            Times.Once);
    }
}