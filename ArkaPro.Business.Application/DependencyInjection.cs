using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ArkaPro.Business.Application.UseCases.BusinessProfile.GetBusinessProfile.Handlers;
using ArkaPro.Business.Application.UseCases.BusinessProfile.GetBusinessProfile.Interfaces;
using ArkaPro.Business.Application.UseCases.BusinessProfile.RemoveBusinessLogo.Handlers;
using ArkaPro.Business.Application.UseCases.BusinessProfile.RemoveBusinessLogo.Interfaces;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UploadBusinessLogo.Handlers;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UploadBusinessLogo.Interfaces;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UpsertBusinessProfile.Handlers;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UpsertBusinessProfile.Interfaces;
using ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Handlers;
using ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Interfaces;

namespace ArkaPro.Business.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Organização nova, pedida pelo ArkaPro.App.Api (empresa, unidade e o usuário como dono)
        services.AddScoped<ICreateOrganizationHandler, CreateOrganizationHandler>();

        // Perfil da empresa e logo
        services.AddScoped<IGetBusinessProfileHandler, GetBusinessProfileHandler>();
        services.AddScoped<IUpsertBusinessProfileHandler, UpsertBusinessProfileHandler>();
        services.AddScoped<IUploadBusinessLogoHandler, UploadBusinessLogoHandler>();
        services.AddScoped<IRemoveBusinessLogoHandler, RemoveBusinessLogoHandler>();

        // Cache: chaves e invalidação (a implementação do ICacheService vem da Infrastructure)
        services.AddSingleton<ArkaPro.Business.Application.Caching.CacheKeys>();
        services.AddScoped<ArkaPro.Business.Application.Onboarding.OnboardingService>();
        services.AddSingleton<ArkaPro.Business.Application.Caching.ICacheInvalidator, ArkaPro.Business.Application.Caching.CacheInvalidator>();

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        return services;
    }
}
