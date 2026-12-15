using Exteriores.Plataforma.Domain.Planes;

namespace Exteriores.Plataforma.Infrastructure.Persistence.Configurations;

/// <summary>Catálogos globales que se crean con la migración. Los Id son fijos para referenciarlos desde pruebas.</summary>
internal static class DatosIniciales
{
    public static readonly DateTimeOffset Fecha = new(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);

    public static readonly Guid PlanStarterId = new("00000000-0000-7000-8000-000000000001");
    public static readonly Guid PlanProId = new("00000000-0000-7000-8000-000000000002");

    /// <summary>Precios en 0 hasta definir la estrategia comercial (Fase 4).</summary>
    public static Plan[] Planes =>
    [
        Plan.Crear(PlanStarterId, "STARTER", "Starter", 0, maxUsuarios: 5, maxSmsMes: 500, Fecha),
        Plan.Crear(PlanProId, "PRO", "Pro", 0, maxUsuarios: 20, maxSmsMes: 3_000, Fecha),
    ];
}
