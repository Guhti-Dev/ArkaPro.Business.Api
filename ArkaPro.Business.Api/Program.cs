using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using ArkaPro.Business.Api.Middleware;
using ArkaPro.Business.Api.Security;
using ArkaPro.Business.Application;
using ArkaPro.Business.Infrastructure;
using ArkaPro.Business.Infrastructure.Persistence;
using ArkaPro.Business.Infrastructure.Persistence.Import;

// ArkaPro.Business.Api — Empresa, unidades e equipe. Parte do antigo monólito arkapro-api (banco próprio).
var builder = WebApplication.CreateBuilder(args);

// Kestrel: default global de 50 MB no body (uploads e PDFs em base64).
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 50 * 1024 * 1024;
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "ArkaPro Business API", Version = "v1" });
});

// Tokens emitidos pelo ArkaPro.Auth.Api (RS256), validados pelas chaves públicas do JWKS de lá
var authSection = builder.Configuration.GetSection("Auth");
var jwksUrl = authSection["JwksUrl"];
if (string.IsNullOrWhiteSpace(jwksUrl))
    throw new InvalidOperationException("Auth__JwksUrl não configurada (ex.: http://arkapro-auth-api:8080/.well-known/jwks.json): sem ela nenhum token é aceito.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;   // rede interna do Docker
        options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
            jwksUrl, new JwksRetriever(), new HttpDocumentRetriever { RequireHttps = false })
        {
            AutomaticRefreshInterval = TimeSpan.FromHours(1),
            // kid desconhecido → relê o JWKS (no máximo a cada 30 s)
            RefreshInterval = TimeSpan.FromSeconds(30),
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = authSection["Issuer"] ?? "arkapro-auth",
            ValidAudience = authSection["Audience"] ?? "arkapro-app",
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ClockSkew = TimeSpan.FromSeconds(30),
        };
        options.Events = new JwtBearerEvents
        {
            // Chave nova no Auth (kid ainda fora do cache): relê o JWKS e valida de novo na mesma
            // chamada. Sem isto a primeira chamada depois da troca daria 401 e o app deslogaria.
            OnAuthenticationFailed = async ctx =>
            {
                if (ctx.Exception is not SecurityTokenSignatureKeyNotFoundException || ctx.Options.ConfigurationManager is null) return;
                var header = ctx.Request.Headers.Authorization.ToString();
                if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return;

                ctx.Options.ConfigurationManager.RequestRefresh();
                var configuration = await ctx.Options.ConfigurationManager.GetConfigurationAsync(ctx.HttpContext.RequestAborted);
                var parameters = ctx.Options.TokenValidationParameters.Clone();
                parameters.IssuerSigningKeys = configuration.SigningKeys;
                var handler = ctx.Options.TokenHandlers.OfType<JsonWebTokenHandler>().FirstOrDefault()
                              ?? new JsonWebTokenHandler { MapInboundClaims = ctx.Options.MapInboundClaims };
                var result = await handler.ValidateTokenAsync(header["Bearer ".Length..].Trim(), parameters);
                if (!result.IsValid) return;
                ctx.Principal = new System.Security.Claims.ClaimsPrincipal(result.ClaimsIdentity);
                ctx.Success();
            },
        };
    });

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
// Rodar local sem o painel: libera o uso (em produção, sem painel = bloqueado)
builder.Services.PostConfigure<ArkaPro.Business.Infrastructure.Settings.ManagerSettings>(m => m.AllowWithoutManager |= builder.Environment.IsDevelopment());

builder.Services.AddHealthChecks()
    .AddCheck<ArkaPro.Business.Api.Health.CacheHealthCheck>("cache")
    .AddCheck<ArkaPro.Business.Api.Health.ManagerHealthCheck>("manager");
builder.Services.AddHostedService<ArkaPro.Business.Api.Health.CacheStatsLogger>();

var corsOrigin = builder.Configuration["CORS_ORIGIN"] ?? "http://localhost:5173";
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(corsOrigin)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

// Migrations e a cópia única do banco principal (o /health só responde depois disto)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
        db.Database.Migrate();
    var importer = scope.ServiceProvider.GetRequiredService<MainDatabaseImporter>();
    await importer.RunAsync(ImportPlan.Tables, ImportPlan.PreCheck, ImportPlan.PreCheckMessage, CancellationToken.None);
    await ImportPlan.AfterImportAsync(db, CancellationToken.None);
}

app.UseMiddleware<ExceptionMiddleware>();

// Documentação só na máquina de desenvolvimento: em produção a API não expõe a lista de rotas
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => { c.SwaggerEndpoint("/swagger/v1/swagger.json", "ArkaPro Business API v1"); c.RoutePrefix = "swagger"; });
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<SubscriptionRequiredMiddleware>();   // depois da autorização: precisa do usuário
app.MapControllers();
// "/health": só o estado (para monitoramento). "/health/details": estado, cache e a importação.
app.MapHealthChecks("/health");
app.MapGet("/health/details", async (Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckService health, MainDatabaseImporter importer, CancellationToken ct) =>
{
    var report = await health.CheckHealthAsync(ct);
    return Results.Json(new
    {
        service = "ArkaPro.Business.Api",
        status = report.Status.ToString(),
        checks = report.Entries.ToDictionary(e => e.Key, e => new
        {
            status = e.Value.Status.ToString(),
            description = e.Value.Description,
            data = e.Value.Data,
        }),
        importacao = await importer.StatusAsync(ct),
    }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
});

// Assinatura obrigatória: sem o painel configurado, em produção ninguém consegue usar o app
if (!app.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(app.Configuration["Manager:BaseUrl"]))
    app.Logger.LogError("Manager__BaseUrl não configurado: o uso do app fica BLOQUEADO (assinatura não verificável). Configure Manager__BaseUrl e Manager__ApiKey.");

app.Run();
