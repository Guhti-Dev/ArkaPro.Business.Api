using ArkaPro.Business.Infrastructure.Caching;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Domain.Interfaces;
using ArkaPro.Business.Infrastructure.Lookups;
using ArkaPro.Business.Infrastructure.Manager;
using ArkaPro.Business.Infrastructure.Notifications;
using ArkaPro.Business.Infrastructure.Peers;
using ArkaPro.Business.Infrastructure.Persistence;
using ArkaPro.Business.Infrastructure.Persistence.Import;
using ArkaPro.Business.Infrastructure.Repositories;
using ArkaPro.Business.Infrastructure.Auth;
using ArkaPro.Business.Infrastructure.Financial;
using ArkaPro.Business.Infrastructure.Settings;
using ArkaPro.Business.Infrastructure.Storage;

namespace ArkaPro.Business.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionString 'DefaultConnection' não configurada.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure(3)));
        services.AddScoped<MainDatabaseImporter>();

        services.Configure<CloudflareR2Settings>(configuration.GetSection("CloudflareR2"));
        services.AddSingleton<IStorageService, CloudflareR2StorageService>();

        // Cache (Redis). Desligado ou sem connection string → NoOp: leituras vão direto ao banco.
        // O prefixo é o MESMO nos serviços Customer, Order e Business: versões por empresa e chaves
        // de sessão/perfil são compartilhadas, então uma mudança num serviço invalida os outros.
        services.Configure<RedisSettings>(configuration.GetSection("Redis"));
        var redis = configuration.GetSection("Redis").Get<RedisSettings>() ?? new RedisSettings();
        if (redis.Enabled && !string.IsNullOrWhiteSpace(redis.ConnectionString))
            services.AddSingleton<RedisCacheService>();
        else
            services.AddSingleton<NoOpCacheService>();
        services.AddSingleton<ICacheService>(sp => (ICacheService?)sp.GetService<RedisCacheService>() ?? sp.GetRequiredService<NoOpCacheService>());
        services.AddSingleton<ICacheHealth>(sp => (ICacheHealth)sp.GetRequiredService<ICacheService>());

        // Notificações (sino): o app lê daqui; quem envia são os outros serviços.
        services.Configure<NotificationSettings>(configuration.GetSection("Notification"));
        var notification = configuration.GetSection("Notification").Get<NotificationSettings>() ?? new NotificationSettings();
        services.AddHttpClient<INotificationClient, NotificationApiClient>(http =>
        {
            if (!string.IsNullOrWhiteSpace(notification.BaseUrl))
                http.BaseAddress = new Uri(notification.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(20);
        });

        // Painel de gerenciamento: exclusão definitiva de empresa (contas de teste)
        services.AddScoped<IBusinessPurgeService, ArkaPro.Business.Infrastructure.Admin.BusinessPurgeService>();

        // Recursos liga/desliga do painel de gerenciamento (rede interna; fail-open)
        services.Configure<ManagerSettings>(configuration.GetSection("Manager"));
        var manager = configuration.GetSection("Manager").Get<ManagerSettings>() ?? new ManagerSettings();
        services.AddHttpClient<IFeatureGate, ManagerFeatureGate>(http =>
        {
            if (!string.IsNullOrWhiteSpace(manager.BaseUrl))
                http.BaseAddress = new Uri(manager.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(3);   // checagem rápida: na dúvida, libera
        });
        // Assinatura obrigatória e pagamento do plano (rotas internas do painel). Checagens de acesso
        // usam 5 s por requisição; gerar/confirmar pagamento espera o gateway (até 40 s)
        services.AddHttpClient<ISubscriptionGate, ManagerSubscriptionGate>(http =>
        {
            if (!string.IsNullOrWhiteSpace(manager.BaseUrl))
                http.BaseAddress = new Uri(manager.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(40);
        });
        services.AddScoped<IBusinessOwnership, BusinessOwnership>();
        services.AddSingleton<IManagerLinkStatus, ManagerLinkStatus>();

        // IA (arkapro-ia-api): só a exclusão de empresa apaga análises e consumo lá
        services.Configure<ArkaPro.Business.Infrastructure.Ai.IaSettings>(configuration.GetSection("Ia"));
        var ia = configuration.GetSection("Ia").Get<ArkaPro.Business.Infrastructure.Ai.IaSettings>() ?? new ArkaPro.Business.Infrastructure.Ai.IaSettings();
        services.AddHttpClient<IAiGateway, ArkaPro.Business.Infrastructure.Ai.AiApiClient>(http =>
        {
            if (!string.IsNullOrWhiteSpace(ia.BaseUrl))
                http.BaseAddress = new Uri(ia.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IBusinessRepository, BusinessRepository>();
        services.AddScoped<IBusinessOnboardingRepository, BusinessOnboardingRepository>();
        services.AddScoped<IBusinessProfileRepository, BusinessProfileRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<BusinessDirectory>();
        services.AddScoped<IFinancialDirectory>(sp => sp.GetRequiredService<BusinessDirectory>());

        // Outros serviços do domínio: Customer (pessoas, usuários, clientes) e Order (orçamentos, catálogo)
        services.Configure<PeerSettings>("Customer", configuration.GetSection("Customer"));
        services.Configure<PeerSettings>("Order", configuration.GetSection("Order"));
        services.AddHttpClient<ICustomerService, CustomerServiceClient>((sp, http) =>
        {
            var url = configuration["Customer:BaseUrl"];
            if (!string.IsNullOrWhiteSpace(url)) http.BaseAddress = new Uri(url.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddHttpClient<IOrderService, OrderServiceClient>((sp, http) =>
        {
            var url = configuration["Order:BaseUrl"];
            if (!string.IsNullOrWhiteSpace(url)) http.BaseAddress = new Uri(url.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(60);
        });

        // Login, senha e sessões ficam no ArkaPro.Auth.Api: daqui só excluímos contas lá
        services.Configure<AuthSettings>(configuration.GetSection("Auth"));
        var auth = configuration.GetSection("Auth").Get<AuthSettings>() ?? new AuthSettings();
        services.AddHttpClient<IAuthAccountsClient, AuthAccountsClient>(http =>
        {
            if (!string.IsNullOrWhiteSpace(auth.BaseUrl))
                http.BaseAddress = new Uri(auth.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(15);
        });

        // Financeiro (ArkaPro.Financial.Api): exclusão de empresa e leitura das unidades
        services.Configure<FinancialSettings>(configuration.GetSection("Financial"));
        var financial = configuration.GetSection("Financial").Get<FinancialSettings>() ?? new FinancialSettings();
        services.AddHttpClient<FinancialClient>(http =>
        {
            if (!string.IsNullOrWhiteSpace(financial.BaseUrl))
                http.BaseAddress = new Uri(financial.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddTransient<IFinancialClient>(sp => sp.GetRequiredService<FinancialClient>());

        return services;
    }
}
