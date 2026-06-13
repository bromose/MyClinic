# EF Core Value Object-strategies for `TimeSlot`

MyClinic demonstrerer tre relevante mappings, som omtalt i kapitel 12:

- `OwnsOne`: klassisk owned type-mapping.
- `ComplexProperty`: EF Core 10 complex type-mapping.
- `ComplexProperty(...).ToJson()`: complex type lagret som JSON-kolonne.

Aktuel implementation i MyClinic bruger `ComplexProperty(...).ToJson()` i
`src/MyClinic.Infrastructure/Configurations/ConsultationConfiguration.cs`.

Som supplerende reference findes søsterprojektet `EfValueObjectsSqlServer2025Demo`,
hvor de tre strategies er sammenlignet side om side.
