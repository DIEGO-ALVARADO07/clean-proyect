using System.Net;
using System.Net.Http.Json;
using Exteriores.Plataforma.Domain.Seguridad;
using Exteriores.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Exteriores.IntegrationTests;

/// <summary>
/// RNF-SEG-01: una empresa nunca ve ni modifica datos de otra. Se prueba cada capa por separado:
/// la API completa, el filtro de EF Core y Row Level Security en PostgreSQL.
/// </summary>
public sealed class AislamientoEntreEmpresasTests(ApiFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Api_CadaDuenoSoloVeLosUsuariosDeSuEmpresa()
    {
        var a = await fixture.CrearEmpresaAsync("Empresa A", Ct);
        var b = await fixture.CrearEmpresaAsync("Empresa B", Ct);

        var usuariosA = await ListarUsuariosAsync(a);
        var usuariosB = await ListarUsuariosAsync(b);

        Assert.All(usuariosA, u => Assert.Equal(a.TenantId, u.TenantId));
        Assert.All(usuariosB, u => Assert.Equal(b.TenantId, u.TenantId));
        Assert.Contains(usuariosA, u => u.Id == a.DuenoId);
        Assert.DoesNotContain(usuariosA, u => u.Id == b.DuenoId);
    }

    [Fact]
    public async Task Api_SinSesionResponde401()
    {
        using var client = fixture.CrearCliente();
        var response = await client.GetAsync("/api/v1/usuarios", Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Api_UnDuenoNoPuedeCrearEmpresas()
    {
        var a = await fixture.CrearEmpresaAsync("Empresa A", Ct);
        var tokens = await fixture.LoginAsync(a.DuenoEmail, a.DuenoPassword, Ct);
        using var client = fixture.CrearCliente(tokens.AccessToken);

        var response = await client.PostAsJsonAsync("/api/v1/admin/empresas", new
        {
            nombreComercial = "Intruder", duenoNombre = "X", duenoEmail = "x@pruebas.test", duenoPassword = "Clave12345",
        }, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Rls_SinEmpresaEnLaSesionLaBaseNoDevuelveNada()
    {
        await fixture.CrearEmpresaAsync("Empresa A", Ct);

        await using var conn = new NpgsqlConnection(fixture.AppConnectionString);
        await conn.OpenAsync(Ct);
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM usuarios", conn);

        Assert.Equal(0L, (long)(await cmd.ExecuteScalarAsync(Ct))!);
    }

    [Fact]
    public async Task Rls_ProtegeAunqueElCodigoOlvideElFiltroDeEmpresa()
    {
        var a = await fixture.CrearEmpresaAsync("Empresa A", Ct);
        await fixture.CrearEmpresaAsync("Empresa B", Ct);

        await using var db = fixture.CrearDbContextApp(new TenantContextSistema(a.TenantId));
        // Simula un error de programación: se quita el filtro de EF Core.
        var usuarios = await db.Usuarios.IgnoreQueryFilters().ToListAsync(Ct);

        Assert.NotEmpty(usuarios);
        Assert.All(usuarios, u => Assert.Equal(a.TenantId, u.TenantId));
    }

    [Fact]
    public async Task Rls_ImpideCrearDatosEnOtraEmpresa()
    {
        var a = await fixture.CrearEmpresaAsync("Empresa A", Ct);
        var b = await fixture.CrearEmpresaAsync("Empresa B", Ct);

        await using var db = fixture.CrearDbContextApp(new TenantContextSistema(a.TenantId));
        db.Usuarios.Add(Usuario.Invitar(b.TenantId, "Intruder", $"intruso.{Guid.NewGuid():N}@pruebas.test", Rol.OficinaId, "en", DateTimeOffset.UtcNow));

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        var postgres = Assert.IsType<PostgresException>(error.InnerException);
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, postgres.SqlState); // violación de política RLS
    }

    [Fact]
    public async Task Rls_ImpideModificarDatosDeOtraEmpresa()
    {
        var a = await fixture.CrearEmpresaAsync("Empresa A", Ct);
        var b = await fixture.CrearEmpresaAsync("Empresa B", Ct);

        await using var db = fixture.CrearDbContextApp(new TenantContextSistema(a.TenantId));
        var filas = await db.Database.ExecuteSqlAsync(
            $"UPDATE usuarios SET nombre = 'Hacked' WHERE id = {b.DuenoId}", Ct);

        Assert.Equal(0, filas);
    }

    [Fact]
    public async Task Elevacion_PermiteVerTodoYTerminaAlLiberarse()
    {
        var a = await fixture.CrearEmpresaAsync("Empresa A", Ct);
        var b = await fixture.CrearEmpresaAsync("Empresa B", Ct);
        var contexto = new TenantContextSistema();

        await using var db = fixture.CrearDbContextApp(contexto);
        List<Guid> elevadas;
        using (contexto.ElevarAccesoSistema())
        {
            elevadas = await db.Usuarios.Where(u => u.TenantId != null).Select(u => u.TenantId!.Value).ToListAsync(Ct);
        }
        var sinElevar = await db.Usuarios.CountAsync(Ct);

        Assert.Contains(a.TenantId, elevadas);
        Assert.Contains(b.TenantId, elevadas);
        Assert.Equal(0, sinElevar);
    }

    private async Task<List<UsuarioDto>> ListarUsuariosAsync(EmpresaPrueba empresa)
    {
        using var client = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);
        return (await client.GetFromJsonAsync<List<UsuarioDto>>("/api/v1/usuarios", Ct))!;
    }
}
