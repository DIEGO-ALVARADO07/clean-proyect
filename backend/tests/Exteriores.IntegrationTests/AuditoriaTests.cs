using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;

namespace Exteriores.IntegrationTests;

/// <summary>RF-AUD-01: bitácora de auditoría, aislada por empresa y de solo inserción.</summary>
public sealed class AuditoriaTests(ApiFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Bitacora_RegistraLaInvitacionConQuienLaHizo()
    {
        var empresa = await fixture.CrearEmpresaAsync("Acme Wash", Ct);
        var email = await fixture.CrearUsuarioAsync(empresa, "TECNICO", "ClaveTecnico1", Ct);
        using var dueno = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);

        var registros = await BitacoraAsync(dueno, "entidad=usuarios");

        var creado = Assert.Single(registros, r =>
            r.GetProperty("accion").GetString() == "crear"
            && r.GetProperty("valoresNuevos").GetProperty("email").GetString() == email);
        Assert.Equal(empresa.DuenoId, creado.GetProperty("usuarioId").GetGuid());
        Assert.Contains(registros, r => r.GetProperty("accion").GetString() == "estado_activo");
        Assert.DoesNotContain(registros, r => r.GetRawText().Contains("passwordHash", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Bitacora_CadaEmpresaSoloVeLaSuya()
    {
        var a = await fixture.CrearEmpresaAsync("Empresa A", Ct);
        var b = await fixture.CrearEmpresaAsync("Empresa B", Ct);
        await fixture.CrearUsuarioAsync(b, "OFICINA", "ClaveOficina1", Ct);
        using var duenoA = await fixture.ClienteDeAsync(a.DuenoEmail, a.DuenoPassword, Ct);

        var registros = await BitacoraAsync(duenoA, "tamano=100");

        Assert.All(registros, r => Assert.Equal(a.TenantId, r.GetProperty("tenantId").GetGuid()));
    }

    [Fact]
    public async Task Bitacora_LaApiNoPuedeBorrarNiEditarRegistros()
    {
        await fixture.CrearEmpresaAsync("Acme Wash", Ct);
        await using var conn = new NpgsqlConnection(fixture.AppConnectionString);
        await conn.OpenAsync(Ct);
        await using var cmd = new NpgsqlCommand("DELETE FROM auditoria", conn);

        var error = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync(Ct));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    private static async Task<List<JsonElement>> BitacoraAsync(HttpClient client, string filtros)
    {
        var respuesta = await client.GetAsync($"/api/v1/auditoria?{filtros}", Ct);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(Ct));
        return [.. json.RootElement.GetProperty("items").EnumerateArray().Select(e => e.Clone())];
    }
}
