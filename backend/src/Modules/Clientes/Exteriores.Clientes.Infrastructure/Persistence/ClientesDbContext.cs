using Exteriores.Clientes.Application;
using Exteriores.Clientes.Domain;
using Exteriores.SharedKernel.Application;
using Exteriores.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Exteriores.Clientes.Infrastructure.Persistence;

/// <summary>
/// Tablas del módulo Clientes y propiedades. Sus migraciones dependen de las de Plataforma (tabla
/// tenants y funciones de RLS), así que se aplican después.
/// </summary>
public sealed class ClientesDbContext(DbContextOptions<ClientesDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext), IClientesDbContext
{
    public const string Modulo = "clientes";

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Propiedad> Propiedades => Set<Propiedad>();
}
