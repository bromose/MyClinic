# EF Core Value Object strategies for `TimeSlot`

MyClinic demonstrates three relevant mappings, as discussed in chapter 12:

- `OwnsOne`: classic owned type mapping.
- `ComplexProperty`: EF Core 10 complex type mapping.
- `ComplexProperty(...).ToJson()`: complex type stored as a JSON column.

The current implementation in MyClinic uses `ComplexProperty(...).ToJson()` in
`src/MyClinic.Infrastructure/Configurations/ConsultationConfiguration.cs`.

As supplementary reference, see the sister project `EfValueObjectsSqlServer2025Demo`,
where the three strategies are compared side by side.
