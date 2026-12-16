using Exteriores.Clientes.Domain;
using Exteriores.SharedKernel.Application;
using Exteriores.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Exteriores.Clientes.Application;

/// <summary>Acceso a datos del módulo para los casos de uso (lo implementa Infrastructure).</summary>
public interface IClientesDbContext
{
    DbSet<Cliente> Clientes { get; }
    DbSet<Propiedad> Propiedades { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public sealed record ContactoDto(Guid Id, CanalContacto Canal, string Valor, bool Principal, bool AdmiteSms, string? Etiqueta);

public sealed record ClienteResumenDto(
    Guid Id,
    TipoCliente Tipo,
    string Nombre,
    string? Empresa,
    string? Correo,
    string? Telefono,
    IReadOnlyList<string> Etiquetas,
    int Propiedades,
    bool Activo,
    DateTimeOffset CreadoEn);

/// <summary>Una propiedad vista desde la ficha del cliente.</summary>
public sealed record PropiedadDeClienteDto(
    Guid Id, string Direccion, string? Direccion2, string Ciudad, string Estado, string CodigoPostal,
    TipoPropiedad Tipo, RolEnPropiedad Rol, bool FacturarA, bool Activa);

public sealed record ClienteDto(
    Guid Id,
    TipoCliente Tipo,
    string Nombre,
    string? Empresa,
    FuenteCliente Fuente,
    string? DireccionFacturacion,
    string? Notas,
    IReadOnlyList<string> Etiquetas,
    bool Activo,
    DateTimeOffset CreadoEn,
    IReadOnlyList<ContactoDto> Contactos,
    IReadOnlyList<PropiedadDeClienteDto> Propiedades);

public sealed record ClienteVinculadoDto(Guid ClienteId, string Nombre, RolEnPropiedad Rol, bool FacturarA);

public sealed record PropiedadResumenDto(
    Guid Id, string Direccion, string? Direccion2, string Ciudad, string Estado, string CodigoPostal,
    TipoPropiedad Tipo, bool Activa, Guid? ClienteFacturaId, string? ClienteFacturaNombre);

public sealed record SuperficieDto(
    Guid Id, TipoSuperficie Tipo, MaterialSuperficie? Material, decimal? Medida, UnidadMedida Unidad, string? Descripcion);

/// <param name="Texto">null si la nota es sensible y el usuario no puede verla (RF-CRM-08).</param>
public sealed record NotaDto(Guid Id, TipoNota Tipo, string? Texto, bool Sensible);

public sealed record PropiedadDto(
    Guid Id,
    string Direccion,
    string? Direccion2,
    string Ciudad,
    string Estado,
    string CodigoPostal,
    decimal? Latitud,
    decimal? Longitud,
    TipoPropiedad Tipo,
    int? Pisos,
    string? ZonaHoraria,
    bool Activa,
    DateTimeOffset CreadoEn,
    IReadOnlyList<ClienteVinculadoDto> Clientes,
    IReadOnlyList<SuperficieDto> Superficies,
    IReadOnlyList<NotaDto> Notas);

internal static class ClientesErrores
{
    public static readonly AppError ClienteNoEncontrado =
        AppError.NotFound("cliente.no_encontrado", "El cliente no existe.");

    public static readonly AppError PropiedadNoEncontrada =
        AppError.NotFound("propiedad.no_encontrada", "La propiedad no existe.");

    public static readonly AppError SinEmpresa =
        AppError.Forbidden("cliente.sin_empresa", "Esta operación la hace un usuario de una empresa.");

    public static AppError Datos(DomainException ex) => AppError.Validation("cliente.datos", ex.Message);
}
