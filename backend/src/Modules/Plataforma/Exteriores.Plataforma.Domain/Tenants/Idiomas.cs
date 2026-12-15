using Exteriores.SharedKernel.Domain;

namespace Exteriores.Plataforma.Domain.Tenants;

/// <summary>R-03: la interfaz está en inglés (EE. UU.) y en español.</summary>
public static class Idiomas
{
    public const string Ingles = "en";
    public const string Espanol = "es";

    public const string Check = "('en','es')";

    public static string Validar(string? idioma)
    {
        var limpio = idioma?.Trim().ToLowerInvariant();
        return limpio is Ingles or Espanol
            ? limpio
            : throw new DomainException("El idioma debe ser 'en' (inglés) o 'es' (español).");
    }
}
