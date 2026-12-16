using Exteriores.Clientes.Domain;
using Exteriores.SharedKernel.Application;
using Exteriores.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Exteriores.Clientes.Application;

/// <summary>RF-CRM-02: agregar una propiedad a un cliente existente.</summary>
public sealed class CrearPropiedadHandler(IClientesDbContext db, ITenantContext tenant, TimeProvider clock)
{
    public async Task<Result<PropiedadDto>> HandleAsync(
        Guid clienteId, RolEnPropiedad rol, DatosPropiedad datos, CancellationToken ct)
    {
        if (tenant.TenantId is not { } tenantId) return Result.Failure<PropiedadDto>(ClientesErrores.SinEmpresa);
        if (!await db.Clientes.AnyAsync(c => c.Id == clienteId, ct))
            return Result.Failure<PropiedadDto>(ClientesErrores.ClienteNoEncontrado);

        Propiedad propiedad;
        try { propiedad = Propiedad.Crear(tenantId, datos, clienteId, rol, clock.GetUtcNow()); }
        catch (DomainException ex) { return Result.Failure<PropiedadDto>(ClientesErrores.Datos(ex)); }

        db.Propiedades.Add(propiedad);
        await db.SaveChangesAsync(ct);
        return Result.Success((await ConsultasPropiedades.PropiedadAsync(db, propiedad.Id, verSensibles: true, ct))!);
    }
}

/// <summary>Datos generales más la ficha técnica completa (RF-CRM-04), que se reemplaza.</summary>
public sealed record ActualizarPropiedadCommand(
    DatosPropiedad Datos, IReadOnlyList<DatosSuperficie> Superficies, IReadOnlyList<DatosNota> Notas);

/// <summary>RF-CRM-02 / RF-CRM-04: editar la dirección y la ficha técnica de una propiedad.</summary>
public sealed class ActualizarPropiedadHandler(IClientesDbContext db)
{
    public async Task<Result<PropiedadDto>> HandleAsync(Guid id, ActualizarPropiedadCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        var propiedad = await ConsultasPropiedades.ParaEditar(db).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (propiedad is null) return Result.Failure<PropiedadDto>(ClientesErrores.PropiedadNoEncontrada);

        try
        {
            propiedad.Actualizar(command.Datos);
            propiedad.DefinirFichaTecnica(command.Superficies, command.Notas);
        }
        catch (DomainException ex) { return Result.Failure<PropiedadDto>(ClientesErrores.Datos(ex)); }

        await db.SaveChangesAsync(ct);
        return Result.Success((await ConsultasPropiedades.PropiedadAsync(db, id, verSensibles: true, ct))!);
    }
}

public sealed class CambiarEstadoPropiedadHandler(IClientesDbContext db)
{
    public async Task<Result<PropiedadDto>> HandleAsync(Guid id, bool activa, CancellationToken ct)
    {
        var propiedad = await db.Propiedades.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (propiedad is null) return Result.Failure<PropiedadDto>(ClientesErrores.PropiedadNoEncontrada);

        if (activa) propiedad.Reactivar();
        else propiedad.Archivar();

        await db.SaveChangesAsync(ct);
        return Result.Success((await ConsultasPropiedades.PropiedadAsync(db, id, verSensibles: true, ct))!);
    }
}

/// <summary>RF-CRM-03: vincular un cliente a la propiedad, cambiar su rol o marcarlo para facturar.</summary>
public sealed class VincularClienteHandler(IClientesDbContext db)
{
    public async Task<Result<PropiedadDto>> HandleAsync(
        Guid propiedadId, Guid clienteId, RolEnPropiedad rol, bool facturarA, CancellationToken ct)
    {
        var propiedad = await ConsultasPropiedades.ParaEditar(db).FirstOrDefaultAsync(p => p.Id == propiedadId, ct);
        if (propiedad is null) return Result.Failure<PropiedadDto>(ClientesErrores.PropiedadNoEncontrada);
        if (!await db.Clientes.AnyAsync(c => c.Id == clienteId, ct))
            return Result.Failure<PropiedadDto>(ClientesErrores.ClienteNoEncontrado);

        try { propiedad.VincularCliente(clienteId, rol, facturarA); }
        catch (DomainException ex) { return Result.Failure<PropiedadDto>(ClientesErrores.Datos(ex)); }

        await db.SaveChangesAsync(ct);
        return Result.Success((await ConsultasPropiedades.PropiedadAsync(db, propiedadId, verSensibles: true, ct))!);
    }
}

public sealed class DesvincularClienteHandler(IClientesDbContext db)
{
    public async Task<Result<PropiedadDto>> HandleAsync(Guid propiedadId, Guid clienteId, CancellationToken ct)
    {
        var propiedad = await ConsultasPropiedades.ParaEditar(db).FirstOrDefaultAsync(p => p.Id == propiedadId, ct);
        if (propiedad is null) return Result.Failure<PropiedadDto>(ClientesErrores.PropiedadNoEncontrada);

        try { propiedad.DesvincularCliente(clienteId); }
        catch (DomainException ex) { return Result.Failure<PropiedadDto>(ClientesErrores.Datos(ex)); }

        await db.SaveChangesAsync(ct);
        return Result.Success((await ConsultasPropiedades.PropiedadAsync(db, propiedadId, verSensibles: true, ct))!);
    }
}

public sealed class ObtenerPropiedadHandler(IClientesDbContext db)
{
    /// <param name="verSensibles">RF-CRM-08: si el usuario puede leer las notas sensibles (códigos de acceso).</param>
    public async Task<Result<PropiedadDto>> HandleAsync(Guid id, bool verSensibles, CancellationToken ct) =>
        await ConsultasPropiedades.PropiedadAsync(db, id, verSensibles, ct) is { } propiedad
            ? Result.Success(propiedad)
            : Result.Failure<PropiedadDto>(ClientesErrores.PropiedadNoEncontrada);
}

public sealed record ListarPropiedadesQuery(string? Buscar, bool? Activa, int? Pagina, int? Tamano);

/// <summary>RF-CRM-06: búsqueda de propiedades por dirección, ciudad, código postal o cliente.</summary>
public sealed class ListarPropiedadesHandler(IClientesDbContext db)
{
    public async Task<Pagina<PropiedadResumenDto>> HandleAsync(ListarPropiedadesQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (numero, tamano) = Paginacion.Normalizar(query.Pagina, query.Tamano);

        var consulta = db.Propiedades.AsNoTracking();
        if (query.Activa is { } activa) consulta = consulta.Where(p => p.Activa == activa);

        if (Busqueda.Crear(query.Buscar) is { } b)
        {
#pragma warning disable CA1304, CA1311, CA1862
            var clientes = db.Clientes.Where(c => c.Nombre.ToUpper().Contains(b.Mayusculas)).Select(c => c.Id);
            consulta = consulta.Where(p =>
                p.Direccion.ToUpper().Contains(b.Mayusculas)
                || p.Ciudad.ToUpper().Contains(b.Mayusculas)
                || p.CodigoPostal.StartsWith(b.Texto)
                || p.Clientes.Any(v => clientes.Contains(v.ClienteId)));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var total = await consulta.CountAsync(ct);
        var items = await consulta
            .OrderBy(p => p.Direccion).ThenBy(p => p.Id)
            .Skip((numero - 1) * tamano).Take(tamano)
            .Select(p => new
            {
                p.Id, p.Direccion, p.Direccion2, p.Ciudad, p.Estado, p.CodigoPostal, p.Tipo, p.Activa,
                ClienteId = p.Clientes.Where(v => v.FacturarA).Select(v => (Guid?)v.ClienteId).FirstOrDefault(),
            })
            .ToListAsync(ct);

        var ids = items.Where(i => i.ClienteId is not null).Select(i => i.ClienteId!.Value).Distinct().ToList();
        var nombres = await db.Clientes.AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.Nombre, ct);

        return new Pagina<PropiedadResumenDto>(
            [.. items.Select(i => new PropiedadResumenDto(
                i.Id, i.Direccion, i.Direccion2, i.Ciudad, i.Estado, i.CodigoPostal, i.Tipo, i.Activa,
                i.ClienteId, i.ClienteId is { } c && nombres.TryGetValue(c, out var n) ? n : null))],
            numero, tamano, total);
    }
}

internal static class ConsultasPropiedades
{
    /// <summary>Clientes, superficies y notas son tipos propios: EF Core los carga siempre con la propiedad.</summary>
    public static IQueryable<Propiedad> ParaEditar(IClientesDbContext db) => db.Propiedades;

    public static async Task<PropiedadDto?> PropiedadAsync(IClientesDbContext db, Guid id, bool verSensibles, CancellationToken ct)
    {
        var p = await ParaEditar(db).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return null;

        var ids = p.Clientes.Select(v => v.ClienteId).ToList();
        var nombres = await db.Clientes.AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.Nombre, ct);

        return new PropiedadDto(
            p.Id, p.Direccion, p.Direccion2, p.Ciudad, p.Estado, p.CodigoPostal, p.Latitud, p.Longitud,
            p.Tipo, p.Pisos, p.ZonaHoraria, p.Activa, p.CreadoEn,
            [.. p.Clientes
                .OrderByDescending(v => v.FacturarA)
                .Select(v => new ClienteVinculadoDto(v.ClienteId, nombres.GetValueOrDefault(v.ClienteId, "?"), v.Rol, v.FacturarA))],
            [.. p.Superficies
                .OrderBy(s => s.Tipo).ThenBy(s => s.Id)
                .Select(s => new SuperficieDto(s.Id, s.Tipo, s.Material, s.Medida, s.Unidad, s.Descripcion))],
            [.. p.Notas
                .OrderBy(n => n.Tipo).ThenBy(n => n.Id)
                .Select(n => new NotaDto(n.Id, n.Tipo, n.Sensible && !verSensibles ? null : n.Texto, n.Sensible))]);
    }
}
