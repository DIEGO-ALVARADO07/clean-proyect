namespace Exteriores.SharedKernel.Domain;

/// <summary>Fecha "de hoy" de la empresa: agendas, vencimientos y horarios se cuentan en su zona horaria.</summary>
public static class FechaEmpresa
{
    /// <summary>Convierte el instante a la hora local de la zona (si la zona no existe, se deja en UTC).</summary>
    public static DateTimeOffset Local(DateTimeOffset ahora, string? zonaHoraria)
    {
        if (string.IsNullOrWhiteSpace(zonaHoraria)) return ahora;
        try { return TimeZoneInfo.ConvertTime(ahora, TimeZoneInfo.FindSystemTimeZoneById(zonaHoraria)); }
        catch (TimeZoneNotFoundException) { return ahora; }
        catch (InvalidTimeZoneException) { return ahora; }
    }

    public static DateOnly Hoy(DateTimeOffset ahora, string? zonaHoraria) => DateOnly.FromDateTime(Local(ahora, zonaHoraria).DateTime);

    /// <summary>true si la zona horaria existe en el sistema (IANA, ej. America/New_York).</summary>
    public static bool ZonaValida(string? zonaHoraria)
    {
        if (string.IsNullOrWhiteSpace(zonaHoraria)) return false;
        try { _ = TimeZoneInfo.FindSystemTimeZoneById(zonaHoraria); return true; }
        catch (TimeZoneNotFoundException) { return false; }
        catch (InvalidTimeZoneException) { return false; }
    }
}
