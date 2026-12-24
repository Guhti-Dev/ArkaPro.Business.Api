using System.Net;
using System.Text.Json;
using FluentValidation;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Domain.Exceptions;

namespace ArkaPro.Business.Api.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException ex)
        {
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            context.Response.ContentType = "application/json";

            var errors = ex.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray()
                );

            var response = new
            {
                type = "validation_error",
                title = "Um ou mais erros de validação ocorreram",
                status = 400,
                errors
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
        catch (UnauthorizedException ex)
        {
            context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
            context.Response.ContentType = "application/json";

            var response = new
            {
                type = "unauthorized",
                title = ex.Message,
                status = 401
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
        catch (NotFoundException ex)
        {
            context.Response.StatusCode = (int)HttpStatusCode.NotFound;
            context.Response.ContentType = "application/json";

            var response = new
            {
                type = "not_found",
                title = ex.Message,
                status = 404
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
        catch (NotificationException ex) when (!ex.Rejected)
        {
            // Notification-api fora: o app trata como "tente mais tarde" (o sino só mantém o último estado)
            context.Response.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
            context.Response.ContentType = "application/json";

            var response = new
            {
                type = "service_unavailable",
                title = ex.Message,
                status = 503
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
        catch (AiServiceException ex)
        {
            // API de IA fora ou não configurada: "tente mais tarde"
            context.Response.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
            context.Response.ContentType = "application/json";

            var response = new
            {
                type = "service_unavailable",
                title = ex.Message,
                status = 503
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
        catch (ArkaPro.Business.Infrastructure.Peers.PeerValidationException ex)
        {
            // Outro serviço do domínio recusou os dados: a resposta dele segue igual (campos e mensagens)
            context.Response.StatusCode = ex.Status;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(ex.Body);
        }
        catch (ArkaPro.Business.Application.Interfaces.PeerServiceException ex)
        {
            _logger.LogWarning(ex, "Serviço {Service} indisponível em {Method} {Path}", ex.Service, context.Request.Method, context.Request.Path);
            context.Response.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                type = "service_unavailable",
                title = "Serviço temporariamente indisponível. Tente de novo em instantes.",
                status = 503
            }));
        }
        catch (DomainException ex)
        {
            context.Response.StatusCode = (int)HttpStatusCode.UnprocessableEntity;
            context.Response.ContentType = "application/json";

            var response = new
            {
                type = "domain_error",
                title = ex.Message,
                status = 422
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";

            var response = new
            {
                type = "internal_error",
                title = "Erro interno no servidor",
                status = 500
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
    }
}