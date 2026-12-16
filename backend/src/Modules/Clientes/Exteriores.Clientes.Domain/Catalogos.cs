namespace Exteriores.Clientes.Domain;

// Los enums se guardan y viajan como texto en minúsculas con guion bajo (PuertaAPuerta → 'puerta_a_puerta').

public enum TipoCliente
{
    Persona,
    Empresa,
}

/// <summary>Cómo llegó el cliente (RF-CRM-01). Alimenta el reporte de fuentes de negocio.</summary>
public enum FuenteCliente
{
    Otro,
    SitioWeb,
    Referido,
    Google,
    RedesSociales,
    PuertaAPuerta,
    Recurrente,
}

public enum CanalContacto
{
    Correo,
    Telefono,
}

public enum TipoPropiedad
{
    Residencial,
    Comercial,
}

/// <summary>Relación de un cliente con una propiedad (RF-CRM-03).</summary>
public enum RolEnPropiedad
{
    Dueno,
    Administrador,
    Inquilino,
}

/// <summary>Partes de la propiedad que se limpian y se miden para cotizar (RF-CRM-04).</summary>
public enum TipoSuperficie
{
    Entrada,
    Acera,
    Patio,
    Terraza,
    Piscina,
    Fachada,
    Techo,
    Ventanas,
    Canaletas,
    Cerca,
    Otra,
}

public enum MaterialSuperficie
{
    Concreto,
    Asfalto,
    Adoquin,
    Piedra,
    Ladrillo,
    Vinilo,
    Estuco,
    Madera,
    Compuesto,
    TejaAsfaltica,
    Metal,
    Vidrio,
    Otro,
}

public enum UnidadMedida
{
    Pie2,
    PieLineal,
    Unidad,
}

/// <summary>Notas de la propiedad: códigos de acceso, mascotas, llave de agua (RF-CRM-04).</summary>
public enum TipoNota
{
    General,
    Acceso,
    Mascota,
    Agua,
}

/// <summary>Estados y territorios de EE. UU. con su código postal de 2 letras.</summary>
public static class EstadosEeuu
{
    public static readonly IReadOnlySet<string> Codigos = new HashSet<string>(StringComparer.Ordinal)
    {
        "AL", "AK", "AZ", "AR", "CA", "CO", "CT", "DE", "DC", "FL", "GA", "HI", "ID", "IL", "IN", "IA", "KS",
        "KY", "LA", "ME", "MD", "MA", "MI", "MN", "MS", "MO", "MT", "NE", "NV", "NH", "NJ", "NM", "NY", "NC",
        "ND", "OH", "OK", "OR", "PA", "RI", "SC", "SD", "TN", "TX", "UT", "VT", "VA", "WA", "WV", "WI", "WY",
        "PR", "VI", "GU", "AS", "MP",
    };
}
