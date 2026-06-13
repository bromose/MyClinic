using MyClinic.Infrastructure;
using MyClinic.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Web/API-specific
builder.Services.AddOpenApi();
builder.Services.AddControllers();

// Application layers — each layer owns its own DI setup
builder.Services
    .AddUseCases()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Seed test data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    new SeedData().Initialize(db);
}

// OpenAPI endpoint (generates /openapi/v1.json)
app.MapOpenApi();

// Scalar UI (available at /scalar/v1)
app.MapScalarApiReference();

app.MapControllers();

app.Run();
