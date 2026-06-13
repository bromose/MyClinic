using MyClinic.Domain.Discount;
using MyClinic.UseCases.Consultations;
using MyClinic.UseCases.Notification;

// Deliberately placed in the Microsoft namespace so the composition root gets the
// extension method without having to add an extra using. Same convention as
// AddControllers, AddDbContext, etc.
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers all use case implementations (application layer).
/// </summary>
public static class UseCasesServiceCollectionExtensions
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        services.AddScoped<ICreateConsultationUseCase, CreateConsultationUseCase>();
        services.AddScoped<ICompleteConsultationUseCase, CompleteConsultationUseCase>();
        services.AddScoped<ICancelConsultationUseCase, CancelConsultationUseCase>();

        // Notification orchestrator (ch. 1 §1.3.10 + ch. 2 §2.3.3 — polymorphism via DI)
        services.AddScoped<IConsultationNotifier, ConsultationNotifier>();

        // Domain services
        services.AddScoped<IDiscountStrategy, StandardDiscount>();
        services.AddScoped<IDiscountStrategy, YouthDiscount>();
        services.AddScoped<IDiscountStrategy, SeniorDiscount>();
        services.AddScoped<IDiscountStrategy, BlackFridayDiscount>();
        services.AddScoped<ICoPaymentCalculator, CoPaymentCalculator>();

        return services;
    