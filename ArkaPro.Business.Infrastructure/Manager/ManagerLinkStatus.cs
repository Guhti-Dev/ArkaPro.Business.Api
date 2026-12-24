using Microsoft.Extensions.Options;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Infrastructure.Settings;

namespace ArkaPro.Business.Infrastructure.Manager;

/// <summary>Última conversa com o painel (singleton), para o /health/details mostrar se URL e chave estão certas.</summary>
public sealed class ManagerLinkStatus : IManagerLinkStatus
{
    private long _successTicks;
    private long _failureTicks;
    private string? _lastError;

    public ManagerLinkStatus(IOptions<ManagerSettings> settings) =>
        Configured = !string.IsNullOrWhiteSpace(settings.Value.BaseUrl);

    public bool Configured { get; }
    public DateTime? LastSuccessAt => At(Interlocked.Read(ref _successTicks));
    public DateTime? LastFailureAt => At(Interlocked.Read(ref _failureTicks));
    public string? LastError => Volatile.Read(ref _lastError);

    public void Success() => Interlocked.Exchange(ref _successTicks, DateTime.UtcNow.Ticks);

    public void Failure(string error)
    {
        Volatile.Write(ref _lastError, error);
        Interlocked.Exchange(ref _failureTicks, DateTime.UtcNow.Ticks);
    }

    private static DateTime? At(long ticks) => ticks == 0 ? null : new DateTime(ticks, DateTimeKind.Utc);
}
