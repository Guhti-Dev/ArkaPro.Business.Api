namespace ArkaPro.Business.Infrastructure.Settings;

/// <summary>Seção "Redis" da configuração (Redis__Enabled, Redis__ConnectionString, Redis__KeyPrefix).</summary>
public class RedisSettings
{
    /// <summary>Desligado (ou sem connection string) = sem cache: toda leitura vai ao banco.</summary>
    public bool Enabled { get; set; }

    /// <summary>Ex.: "redis:6379,password=...,abortConnect=false".</summary>
    public string? ConnectionString { get; set; }

    /// <summary>Separa ambientes que dividam o mesmo Redis (ex.: "arka:prd").</summary>
    public string KeyPrefix { get; set; } = "arka:dev";
}
