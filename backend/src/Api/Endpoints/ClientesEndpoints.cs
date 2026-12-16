using Exteriores.Api.Seguridad;
using Exteriores.Clientes.Application;
using Exteriores.Clientes.Domain;
using Exteriores.Plataforma.Domain.Seguridad;
using Exteriores.SharedKernel.Application;

namespace Exteriores.Api.Endpoints;

internal static class ClientesEndpoints
{
    public sealed record ContactoRequest(CanalContacto Canal, string Valor, bool Principal, bool AdmiteSms, string? Etiqueta);

    public sealed record ClienteRequest(
        TipoCliente Tipo,
        string Nombre,
        string? Empresa,
        FuenteCliente? Fuente,
        string? DireccionFacturacion,
        string? Notas,
        IReadOnlyList<string>? Etiquetas,
        IReadOnlyList<ContactoRequest>? Contactos)
    {
        public DatosCliente ADatos() => new(
            Tipo, Nombre, Empresa, Fuente ?? FuenteCliente.Otro, DireccionFacturacion, Notas, Etiquetas,
            [.. (Contactos ?? []).Select(c => new DatosContacto(c.Canal, c.Valor, c.Principal, c.AdmiteSms, c.Etiqueta))]);
    }

    public sealed record DireccionRequest(
        string Direccion,
        string? Direccion2,
        string Ciudad,
        string Estado,
        string CodigoPostal,
        TipoPropiedad? Tipo,
        int? Pisos,
        decimal? Latitud,
        decimal? Longitud,
        string? ZonaHoraria)
    {
        public DatosPropiedad ADatos() => new(
            Direccion, Ciudad, Estado, CodigoPostal, Direccion2, Tipo ?? TipoPropiedad.Residencial, Pisos, Latitud, Longitud, ZonaHoraria);
    }

    /// <param name="Propiedad">Opcional: la primera propiedad del cliente, que queda como dueño y a quien se factura.</param>
    public sealed record CrearClienteRequest(ClienteRequest Cliente, DireccionRequest? Propiedad, RolEnPropiedad? Rol);

    public sealed record CrearPropiedadRequest(Guid ClienteId, RolEnPropiedad? Rol, DireccionRequest Propiedad);

    public sealed record SuperficieRequest(
        Guid? Id, TipoSuperficie Tipo, MaterialSuperficie? Material, decimal? Medida, UnidadMedida Unidad, string? Descripcion);

    public sealed record NotaRequest(Guid? Id, TipoNota Tipo, string Texto, bool Sensible);

    public sealed record ActualizarPropiedadRequest(
        DireccionRequest Propiedad, IReadOnlyList<SuperficieRequest>? Superficies, IReadOnlyList<NotaRequest>? Notas);

    public sealed record VinculoRequest(RolEnPropiedad Rol, bool FacturarA);

    public static IEndpointRouteBuilder MapClientesEndpoints(this IEndpointRouteBuilder app)
    {
        var clientes = app.MapGroup("/api/v1/clientes").WithTags("Clientes");

        clientes.MapGet("", async (string? buscar, bool? activo, string? etiqueta, int? pagina, int? tamano,
                ListarClientesHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(new ListarClientesQuery(buscar, activo ?? true, etiqueta, pagina, tamano), ct)))
            .RequirePermiso(Permisos.ClientesVer)
            .WithSummary("Buscar clientes por nombre, empresa, correo, teléfono o dirección (RF-CRM-06). Por defecto, solo activos");

        clientes.MapGet("/etiquetas", async (ListarEtiquetasHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(ct)))
            .RequirePermiso(Permisos.ClientesVer)
            .WithSummary("Etiquetas en uso en la empresa");

        clientes.MapGet("/{id:guid}", async (Guid id, ObtenerClienteHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, ct)))
            .RequirePermiso(Permisos.ClientesVer)
            .WithSummary("Ficha del cliente con sus contactos y propiedades");

        clientes.MapPost("", async (CrearClienteRequest r, CrearClienteHandler handler, CancellationToken ct) =>
            {
                var propiedad = r.Propiedad is null ? null : new PropiedadInicial(r.Propiedad.ADatos(), r.Rol ?? RolEnPropiedad.Dueno);
                var result = await handler.HandleAsync(r.Cliente.ADatos(), propiedad, ct);
                return result.IsSuccess
                    ? Results.Created($"/api/v1/clientes/{result.Value.Id}", result.Value)
                    : result.Error!.ToProblem();
            })
            .RequirePermiso(Permisos.ClientesGestionar)
            .WithSummary("Crear un cliente y, si se indica, su primera propiedad (RF-CRM-01)");

        clientes.MapPut("/{id:guid}", async (Guid id, ClienteRequest r, ActualizarClienteHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, r.ADatos(), ct)))
            .RequirePermiso(Permisos.ClientesGestionar)
            .WithSummary("Editar un cliente; los contactos enviados reemplazan a los actuales");

        clientes.MapPost("/{id:guid}/archivar", async (Guid id, CambiarEstadoClienteHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, activo: false, ct)))
            .RequirePermiso(Permisos.ClientesGestionar)
            .WithSummary("Archivar un cliente (no se borra: conserva su historia)");

        clientes.MapPost("/{id:guid}/reactivar", async (Guid id, CambiarEstadoClienteHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, activo: true, ct)))
            .RequirePermiso(Permisos.ClientesGestionar)
            .WithSummary("Reactivar un cliente archivado");

        var propiedades = app.MapGroup("/api/v1/propiedades").WithTags("Propiedades");

        propiedades.MapGet("", async (string? buscar, bool? activa, int? pagina, int? tamano,
                ListarPropiedadesHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(new ListarPropiedadesQuery(buscar, activa ?? true, pagina, tamano), ct)))
            .RequirePermiso(Permisos.ClientesVer)
            .WithSummary("Buscar propiedades por dirección, ciudad, código postal o cliente (RF-CRM-06)");

        propiedades.MapGet("/{id:guid}", async (Guid id, HttpContext http, ObtenerPropiedadHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, http.User.TienePermiso(Permisos.ClientesGestionar), ct)))
            .RequirePermiso(Permisos.ClientesVer)
            .WithSummary("Propiedad con sus clientes, ficha técnica y notas. Las notas sensibles solo las lee quien gestiona clientes (RF-CRM-08)");

        propiedades.MapPost("", async (CrearPropiedadRequest r, CrearPropiedadHandler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(r.ClienteId, r.Rol ?? RolEnPropiedad.Dueno, r.Propiedad.ADatos(), ct);
                return result.IsSuccess
                    ? Results.Created($"/api/v1/propiedades/{result.Value.Id}", result.Value)
                    : result.Error!.ToProblem();
            })
            .RequirePermiso(Permisos.ClientesGestionar)
            .WithSummary("Agregar una propiedad a un cliente (RF-CRM-02)");

        propiedades.MapPut("/{id:guid}", async (Guid id, ActualizarPropiedadRequest r, ActualizarPropiedadHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, new ActualizarPropiedadCommand(
                    r.Propiedad.ADatos(),
                    [.. (r.Superficies ?? []).Select(s => new DatosSuperficie(s.Id, s.Tipo, s.Material, s.Medida, s.Unidad, s.Descripcion))],
                    [.. (r.Notas ?? []).Select(n => new DatosNota(n.Id, n.Tipo, n.Texto, n.Sensible))]), ct)))
            .RequirePermiso(Permisos.ClientesGestionar)
            .WithSummary("Editar la dirección y la ficha técnica (superficies y notas se reemplazan) (RF-CRM-04)");

        propiedades.MapPost("/{id:guid}/archivar", async (Guid id, CambiarEstadoPropiedadHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, activa: false, ct)))
            .RequirePermiso(Permisos.ClientesGestionar)
            .WithSummary("Archivar una propiedad");

        propiedades.MapPost("/{id:guid}/reactivar", async (Guid id, CambiarEstadoPropiedadHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, activa: true, ct)))
            .RequirePermiso(Permisos.ClientesGestionar)
            .WithSummary("Reactivar una propiedad archivada");

        propiedades.MapPut("/{id:guid}/clientes/{clienteId:guid}", async (Guid id, Guid clienteId, VinculoRequest r,
                VincularClienteHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, clienteId, r.Rol, r.FacturarA, ct)))
            .RequirePermiso(Permisos.ClientesGestionar)
            .WithSummary("Vincular un cliente a la propiedad o cambiar su rol; facturarA lo vuelve el cliente que recibe la factura (RF-CRM-03)");

        propiedades.MapDelete("/{id:guid}/clientes/{clienteId:guid}", async (Guid id, Guid clienteId,
                DesvincularClienteHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, clienteId, ct)))
            .RequirePermiso(Permisos.ClientesGestionar)
            .WithSummary("Quitar un cliente de la propiedad (debe quedar al menos uno)");

        return app;
    }

    private static IResult Responder<T>(Result<T> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
}
