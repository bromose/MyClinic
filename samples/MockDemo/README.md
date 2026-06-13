# Mock demo with Moq

This project demonstrates how to test a class independently of its dependencies by using a mock object.

The example uses:

- `BusinessLogic`: the code under test.
- `BusinessLogic.Test`: unit tests written with xUnit and Moq.
- `Moq`: a library for creating mock objects in C#.

## What is a mock?

A mock is an object that behaves like a real dependency, but where you decide what it should return.

Mocks are often used in unit tests when you want to test a single class in isolation. Instead of using a real service, database, file, API, or random calculation, you create a mock object and control its responses.

The benefit is that the test becomes:

- more predictable
- faster
- independent of other classes
- easier to debug

## The problem in this demo

`CalculatePriceService` calculates a price after discount:

```csharp
var discountPercent = _discountService.CalculateDiscountPercent(price);
var priceWithDiscount = price * (1 - discountPercent / 100);
```

The service depends on `ICalculateDiscountService`, which calculates the discount percentage.

The concrete `CalculateDiscountService` returns a random discount between 0 and 80:

```csharp
return Random.Shared.Next(0, 81);
```

That is a problem in a unit test, because the test does not know which discount will come back. If the discount is random, the result is random too.

## Why use an interface?

`CalculatePriceService` receives its dependency through the constructor:

```csharp
public CalculatePriceService(ICalculateDiscountService discountService)
{
    _discountService = discountService;
}
```

This means the test can give the service a mock version of `ICalculateDiscountService` instead of the real `CalculateDiscountService`.

This is called dependency injection.

## The test with Moq

The test lives in `BusinessLogic.Test/CalculatePriceServiceTest.cs`.

The test creates a mock:

```csharp
var discountServiceMock = new Mock<ICalculateDiscountService>();
```

Then it decides what the mock should return:

```csharp
discountServiceMock
    .Setup(service => service.CalculateDiscountPercent(price))
    .Returns(discountPercent);
```

If `CalculatePriceService` asks for the discount for the price `200`, the mock returns `25`.

That makes the test deterministic:

- price: `200`
- discount: `25%`
- expected price after discount: `150`

## Arrange, Act, Assert

The test is structured using Arrange, Act, and Assert:

```csharp
// Arrange
var price = 200;
var discountPercent = 25;
var expected = 150;

// Act
var actual = service.CalculatePriceWithDiscount(price);

// Assert
Assert.Equal(expected, actual);
```

### Arrange

This is where the test is prepared:

- input data
- expected result
- mock object
- the class under test

### Act

This is where the method under test is called.

### Assert

This is where the result is checked for correctness.

The test also verifies that `CalculatePriceService` actually calls the discount service:

```csharp
discountServiceMock.Verify(
    service => service.CalculateDiscountPercent(price),
    Times.Once);
```

This means: the method `CalculateDiscountPercent` must have been called exactly once.

## What does the demo show?

The demo shows that `CalculatePriceService` can be tested without using the real `CalculateDiscountService`.

That matters because the real discount service returns random values. By mocking the discount service, the test can focus on what it is actually supposed to test:

> Does `CalculatePriceService` calculate the price correctly when given a specific discount percentage?

## Run the tests

Run all tests from the project root folder:

```powershell
dotnet test
```

The expected result is that the test passes.

## Visual Studio Test Explorer

The test project also includes the packages `Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio`.

They allow Visual Studio Test Explorer to discover and run the xUnit tests directly from Visual Studio.
