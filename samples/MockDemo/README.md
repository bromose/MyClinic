# Mock-demo med Moq

Dette projekt demonstrerer, hvordan man kan teste en klasse uafhængigt af dens afhængigheder ved hjælp af et mock-objekt.

Eksemplet bruger:

- `BusinessLogic`: kode der skal testes.
- `BusinessLogic.Test`: unit tests skrevet med xUnit og Moq.
- `Moq`: et bibliotek til at oprette mock-objekter i C#.

## Hvad er et mock?

Et mock er et objekt, som opfører sig som en rigtig afhængighed, men hvor vi selv bestemmer, hvad det skal returnere.

Det bruges ofte i unit tests, når vi vil teste én klasse isoleret. I stedet for at bruge en rigtig service, database, fil, API eller tilfældig calculation, laver vi et mock-objekt og styrer dets svar.

Fordelen er, at testen bliver:

- mere forudsigelig
- hurtigere
- uafhængig af andre klasser
- nemmere at fejlsøge

## Demoens problem

`CalculatePriceService` beregner en price efter discount:

```csharp
var discountProcent = _beregnDiscountService.CalculateDiscountProcent(price);
var priceWithDiscount = price * (1 - discountProcent / 100);
```

Servicen afhænger af `ICalculateDiscountService`, som beregner discountprocenten.

Den konkrete `CalculateDiscountService` returnerer en tilfældig discount mellem 0 og 80:

```csharp
return Random.Shared.Next(0, 81);
```

Det er et problem i en unit test, fordi testen ikke ved, hvilken discount der kommer tilbage. Hvis discountten er tilfældig, bliver resultatet også tilfældigt.

## Hvorfor bruger vi et interface?

`CalculatePriceService` modtager sin afhængighed gennem constructoren:

```csharp
public CalculatePriceService(ICalculateDiscountService beregnDiscountService)
{
    _beregnDiscountService = beregnDiscountService;
}
```

Det betyder, at testen kan give servicen en mock-version af `ICalculateDiscountService` i stedet for den rigtige `CalculateDiscountService`.

Det kaldes dependency injection.

## Testen med Moq

Testen ligger i `BusinessLogic.Test/CalculatePriceServiceTest.cs`.

I testen opretter vi et mock:

```csharp
var beregnDiscountServiceMock = new Mock<ICalculateDiscountService>();
```

Derefter bestemmer vi, hvad mocken skal returnere:

```csharp
beregnDiscountServiceMock
    .Setup(service => service.CalculateDiscountProcent(price))
    .Returns(discountProcent);
```

Hvis `CalculatePriceService` spørger efter discount for the price `200`, returnerer mocken `25`.

Det gør testen deterministisk:

- price: `200`
- discount: `25%`
- forventet price efter discount: `150`

## Arrange, Act, Assert

Testen er struktureret efter Arrange, Act og Assert:

```csharp
// Arrange
var price = 200;
var discountProcent = 25;
var expected = 150;

// Act
var actual = service.CalculatePriceWithDiscount(price);

// Assert
Assert.Equal(expected, actual);
```

### Arrange

Her forbereder vi testen:

- inputdata
- forventet result
- mock-objekt
- den klasse der skal testes

### Act

Her kalder vi den metode, vi vil teste.

### Assert

Her kontrollerer vi, at resultatet er korrekt.

Testen verificerer også, at `CalculatePriceService` faktisk kalder the discount service:

```csharp
beregnDiscountServiceMock.Verify(
    service => service.CalculateDiscountProcent(price),
    Times.Once);
```

Det betyder: metoden `CalculateDiscountProcent` skal være kaldt præcis én gang.

## Hvad viser demoen?

Demoen viser, at `CalculatePriceService` kan testes uden at bruge den rigtige `CalculateDiscountService`.

Det er vigtigt, fordi den rigtige discount service returnerer tilfældige værdier. Ved at mocke the discount service kan testen fokusere på det, den faktisk skal teste:

> Calculateer `CalculatePriceService` the price korrekt, når den får en bestemt discountprocent?

## Kør testene

Kør alle tests fra projektets rodmappe:

```powershell
dotnet test
```

Forventet result er, at testen passerer.

## Visual Studio Test Explorer

Testprojektet indeholder også pakkerne `Microsoft.NET.Test.Sdk` og `xunit.runner.visualstudio`.

De gør det muligt for Visual Studio Test Explorer at finde og køre xUnit-testene direkte fra Visual Studio.
