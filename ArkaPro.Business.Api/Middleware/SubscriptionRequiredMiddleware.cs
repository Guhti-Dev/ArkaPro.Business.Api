using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Api.Middleware;

/// <summary>
/// Toda ação de uma empresa sem assinatura em vigor é recusada com 402
/// { type: "subscription_required" } — o app leva para a tela de planos. Sem como confirmar
/// (painel fora e sem cópia recente): 503 { type: "subscription_unverified" }. Com assinatura, nada é
/// acrescentado à resposta. A consulta vem do Redis (ISubscriptionGate); o painel só é chamado
/// depois de alguma mudança na assinatura.
/// </summary>
public class SubscriptionRequiredMiddleware
{
    /// <summary>Liberadas sem assinatura: entrar/sair, escolher o plano, perfil e recursos (montar a tela).</summary>
    private static readonly string[] OpenPrefixes =
    [
        "/api/session", "/api/subscription", "/api/profile", "/api/features", "/api/files",
        "/internal", "/health",
    ];

    private readonly RequestDelegate _next;

    public SubscriptionRequiredMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, ISubscriptionGate subscriptions)
    {
        if (!MustCheck(context, out var businessId))
        {
            await _next(context);
            return;
        }

        var access = await subscriptions.GetAsync(businessId, context.RequestAborted);
        if (access.Verified && access.HasSubscription)
        {
            await _next(context);
            return;
        }

        if (!access.Verified)
            await Reject(context, StatusCodes.Status503ServiceUnavailable, "subscription_unverified",
                "Não foi possível verificar sua assinatura. Tente de novo em instantes.");
        else
            await Reject(context, StatusCodes.Status402PaymentRequired, "subscription_required", "Escolha um plano para continuar.");
    }

    private static async Task Reject(HttpContext context, int status, string type, string title)
    {
        context.Response.StatusCode  = status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(new { type, title, status }, JsonSerializerOptions.Web), context.RequestAborted);
    }

    private static bool MustCheck(HttpContext context, out Guid businessId)
    {
        businessId = Guid.Empty;
        if (context.User.Identity?.IsAuthenticated != true) return false;
        if (context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null) return false;   // aprovação pública, arquivos…

        var path = context.Request.Path;
        foreach (var prefix in OpenPrefixes)
            if (path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase)) return false;

        return Guid.TryParse(context.User.FindFirstValue("business_id"), out businessId);
    }
}
