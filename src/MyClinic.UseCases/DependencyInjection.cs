using MyClinic.Domain.Discount;
using MyClinic.UseCases.Consultations;
using MyClinic.UseCases.Notification;

// Bevidst placeret i Microsoft-namespace så composition root får extension metoden
// ind uden at skulle tilføje et ekstra using. Samme konvention som AddControllers,
// AddDbContext osv.
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registrerer alle use case-implementeringer (application layer).
/// </summary>
public static class UseCasesServiceCollectionExtensions
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        services.AddScoped<ICreateConsultationUseCase, CreateConsultationUseCase>();
        services.AddScoped<ICompleteConsultationUseCase, CompleteConsultationUseCase>();
        services.AddScoped<ICancelConsultationUseCase, CancelConsultationUseCase>();

        // Notifications-orkestrator (kap. 1 §1.3.10 + kap. 2 §2.3.3 — polymorfi via DI)
        services.AddScoped<IConsultationNotifier, ConsultationNotifier>();

        // Domainservices
        services.AddScoped<IDiscountStrategy, StandardDiscount>();
        services.AddScoped<IDiscountStrategy, YouthDiscount>();
        services.AddScoped<IDiscountStrategy, SeniorDiscount>();
        services.AddScoped<IDiscountStrategy, BlackFridayDiscount>();
        services.AddScoped<ICoPaymentCalculator, CoPaymentCalculator>();

        return services;
    }
}
