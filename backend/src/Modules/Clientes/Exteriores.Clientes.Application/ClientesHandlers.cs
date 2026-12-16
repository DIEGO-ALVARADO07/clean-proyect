using System.Text;
using Exteriores.Clientes.Domain;
using Exteriores.SharedKernel.Application;
using Exteriores.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Exteriores.Clientes.Application;

/// <summary>Propiedad que se crea junto con el cliente (el caso común: un cliente, una casa).</summary>
public sealed record PropiedadInicial(DatosPropiedad Datos, RolEnPropiedad Rol = RolEnPropiedad.Dueno);

/// <summary>RF-CRM-01: crear un cliente y, si se indica, su primera propiedad.</summary>
public sealed class CrearClienteHandler(IClientesDbContext db, ITenantContext tenant, TimeProvider clock)
{
    public async Task<Result<ClienteDto>> HandleAsync(DatosCliente datos, PropiedadInicial? propiedad, CancellationToken ct)
    {
        if (tenant.TenantId is not { } tenantId) return Result.Failure<ClienteDto>(ClientesErrores.SinEmpresa);

        Cliente cliente;
        try
        {
            var ahora = clock.GetUtcNow();
            cliente = Cliente.Crear(tenantId, datos, ahora);
            db.Clientes.Add(cliente);
            if (propiedad is not null)
                db.Propiedades.Add(Propiedad.Crear(tenantId, propiedad.Datos, cliente.Id, propiedad.Rol, ahora));
        }
        catch (DomainException ex) { return Result.Failure<ClienteDto>(ClientesErrores.Datos(ex)); }

        // Cliente y propiedad se guardan juntos (un solo SaveChanges, una transacción).
        await db.SaveChangesAsync(ct);
        return Result.Success(await ConsultasClientes.ClienteAsync(db, cliente.Id, ct) ?? throw new InvalidOperationException());
    }
}

/// <summary>RF-CRM-01: editar los datos y contactos de un cliente.</summary>
public sealed class ActualizarClienteHandler(IClientesDbContext db)
{
    public async Task<Result<ClienteDto>> HandleAsync(Guid id, DatosCliente datos, CancellationToken ct)
    {
        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (cliente is null) return Result.Failure<ClienteDto>(ClientesErrores.ClienteNoEncontrado);

        try { cliente.Actualizar(datos); }
        catch (DomainException ex) { return Result.Failure<ClienteDto>(ClientesErrores.Datos(ex)); }

        await db.SaveChangesAsync(ct);
        return Result.Success((await ConsultasClientes.ClienteAsync(db, id, ct))!);
    }
}

/// <summary>Archivar o reactivar un cliente (no se borra: conserva su historia).</summary>
public sealed class CambiarEstadoClienteHandler(IClientesDbContext db)
{
    public async Task<Result<ClienteDto>> HandleAsync(Guid id, bool activo, CancellationToken ct)
    {
        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (cliente is null) return Result.Failure<ClienteDto>(ClientesErrores.ClienteNoEncontrado);

        if (activo) cliente.Reactivar();
        else cliente.Archivar();

        await db.SaveChangesAsync(ct);
        return Result.Success((await ConsultasClientes.ClienteAsync(db, id, ct))!);
    }
}

public sealed class ObtenerClienteHandler(IClientesDbContext db)
{
    public async Task<Result<ClienteDto>> HandleAsync(Guid id, CancellationToken ct) =>
        await ConsultasClientes.ClienteAsync(db, id, ct) is { } cliente
            ? Result.Success(cliente)
            : Result.Failure<ClienteDto>(ClientesErrores.ClienteNoEncontrado);
}

/// <param name="Buscar">Nombre, empresa, correo, teléfono o dirección de alguna de sus propiedades.</param>
/// <param name="Activo">null = todos; por defecto la API pide solo los activos.</param>
public sealed record ListarClientesQuery(string? Buscar, bool? Activo, string? Etiqueta, int? Pagina, int? Tamano);

/// <summary>RF-CRM-06: búsqueda rápida de clientes.</summary>
public sealed class ListarClientesHandler(IClientesDbContext db)
{
    public async Task<Pagina<ClienteResumenDto>> HandleAsync(ListarClientesQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (numero, tamano) = Paginacion.Normalizar(query.Pagina, query.Tamano);

        var consulta = db.Clientes.AsNoTracking();
        if (query.Activo is { } activo) consulta = consulta.Where(c => c.Activo == activo);
        if (!string.IsNullOrWhiteSpace(query.Etiqueta))
        {
            var etiqueta = query.Etiqueta.Trim();
            consulta = consulta.Where(c => c.Etiquetas.Contains(etiqueta));
        }

        if (Busqueda.Crear(query.Buscar) is { } b)
        {
            // Estas expresiones no corren en .NET: EF Core las traduce a SQL (upper(...), strpos(...)).
#pragma warning disable CA1304, CA1311, CA1862
            var porDireccion = db.Propiedades
                .Where(p => p.Direccion.ToUpper().Contains(b.Mayusculas) || p.Ciudad.ToUpper().Contains(b.Mayusculas)
                    || p.CodigoPostal.StartsWith(b.Texto))
                .SelectMany(p => p.Clientes.Select(v => v.ClienteId));

            consulta = consulta.Where(c =>
                c.Nombre.ToUpper().Contains(b.Mayusculas)
                || (c.Empresa != null && c.Empresa.ToUpper().Contains(b.Mayusculas))
                || c.Contactos.Any(k => k.Valor.Contains(b.Minusculas)
                    || (b.Digitos != null && k.Canal == CanalContacto.Telefono && k.Valor.Contains(b.Digitos)))
                || porDireccion.Contains(c.Id));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var total = await consulta.CountAsync(ct);
        var items = await consulta
            .OrderBy(c => c.Nombre).ThenBy(c => c.Id)
            .Skip((numero - 1) * tamano).Take(tamano)
            .Select(c => new ClienteResumenDto(
                c.Id, c.Tipo, c.Nombre, c.Empresa,
                c.Contactos.Where(k => k.Canal == CanalContacto.Correo && k.Principal).Select(k => k.Valor).FirstOrDefault(),
                c.Contactos.Where(k => k.Canal == CanalContacto.Telefono && k.Principal).Select(k => k.Valor).FirstOrDefault(),
                c.Etiquetas,
                db.Propiedades.Count(p => p.Clientes.Any(v => v.ClienteId == c.Id)),
                c.Activo, c.CreadoEn))
            .ToListAsync(ct);

        return new Pagina<ClienteResumenDto>(items, numero, tamano, total);
    }
}

/// <summary>Etiquetas en uso en la empresa, para sugerirlas al escribir y filtrar.</summary>
public sealed class ListarEtiquetasHandler(IClientesDbContext db)
{
    public async Task<IReadOnlyList<string>> HandleAsync(CancellationToken ct) =>
        await db.Clientes.AsNoTracking()
            .SelectMany(c => c.Etiquetas)
            .Distinct()
            .OrderBy(e => e)
            .ToListAsync(ct);
}

/// <summary>Texto de búsqueda preparado para comparar contra nombres, correos y teléfonos.</summary>
internal sealed record Busqueda(string Texto, string Mayusculas, string Minusculas, string? Digitos)
{
    public static Busqueda? Crear(string? buscar)
    {
        if (string.IsNullOrWhiteSpace(buscar)) return null;
        var texto = buscar.Trim();
        if (texto.Length > 100) texto = texto[..100];

        var digitos = new StringBuilder();
        foreach (var c in texto)
            if (char.IsAsciiDigit(c)) digitos.Append(c);

        // Con 3 dígitos o más se busca también en los teléfonos, sin importar guiones ni paréntesis.
        return new Busqueda(texto, texto.ToUpperInvariant(), texto.ToLowerInvariant(),
            digitos.Length >= 3 ? digitos.ToString() : null);
    }
}

internal static class ConsultasClientes
{
    public static async Task<ClienteDto?> ClienteAsync(IClientesDbContext db, Guid id, CancellationToken ct)
    {
        var cliente = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (cliente is null) return null;

        var propiedades = await db.Propiedades.AsNoTracking()
            .Where(p => p.Clientes.Any(v => v.ClienteId == id))
            .OrderByDescending(p => p.Activa).ThenBy(p => p.Direccion)
            .Select(p => new
            {
                p.Id, p.Direccion, p.Direccion2, p.Ciudad, p.Estado, p.CodigoPostal, p.Tipo, p.Activa,
                Vinculo = p.Clientes.First(v => v.ClienteId == id),
            })
            .ToListAsync(ct);

        return new ClienteDto(
            cliente.Id, cliente.Tipo, cliente.Nombre, cliente.Empresa, cliente.Fuente, cliente.DireccionFacturacion,
            cliente.Notas, cliente.Etiquetas, cliente.Activo, cliente.CreadoEn,
            [.. cliente.Contactos
                .OrderBy(k => k.Canal).ThenByDescending(k => k.Principal)
                .Select(k => new ContactoDto(k.Id, k.Canal, k.Valor, k.Principal, k.AdmiteSms, k.Etiqueta))],
            [.. propiedades.Select(p => new PropiedadDeClienteDto(
                p.Id, p.Direccion, p.Direccion2, p.Ciudad, p.Estado, p.CodigoPostal, p.Tipo,
                p.Vinculo.Rol, p.Vinculo.FacturarA, p.Activa))]);
    }
}
