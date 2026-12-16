using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Exteriores.IntegrationTests;

/// <summary>RF-PLT-02, 04, 05 y 06: invitaciones, roles base, suspensión de empresas e idioma.</summary>
public sealed class UsuariosYEmpresasTests(ApiFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Invitacion_ElInvitadoCreaSuContrasenaYPuedeEntrar()
    {
        var empresa = await fixture.CrearEmpresaAsync("Acme Wash", Ct);

        var email = await fixture.CrearUsuarioAsync(empresa, "TECNICO", "ClaveTecnico1", Ct);
        var tokens = await fixture.LoginAsync(email, "ClaveTecnico1", Ct);

        Assert.False(string.IsNullOrEmpty(tokens.AccessToken));
        using var dueno = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);
        var usuarios = (await dueno.GetFromJsonAsync<List<UsuarioDto>>("/api/v1/usuarios", Ct))!;
        var tecnico = Assert.Single(usuarios, u => u.Email == email);
        Assert.Equal("activo", tecnico.Estado);
        Assert.Equal(["TECNICO"], tecnico.Roles);
    }

    [Fact]
    public async Task Invitacion_ElEnlaceSoloSirveUnaVez()
    {
        var empresa = await fixture.CrearEmpresaAsync("Acme Wash", Ct);
        var email = await fixture.CrearUsuarioAsync(empresa, "OFICINA", "ClaveOficina1", Ct);
        using var anonimo = fixture.CrearCliente();

        var reuso = await anonimo.PostAsJsonAsync("/api/v1/auth/aceptar-invitacion",
            new { token = fixture.Correos.TokenDeInvitacion(email), password = "OtraClave123" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, reuso.StatusCode);
        Assert.Equal("invitacion.invalida", await CodigoAsync(reuso));
    }

    [Fact]
    public async Task Invitacion_UnInvitadoSinAceptarNoPuedeEntrar()
    {
        var empresa = await fixture.CrearEmpresaAsync("Acme Wash", Ct);
        using var dueno = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);
        var email = $"pendiente.{Guid.NewGuid():N}@pruebas.test";
        (await dueno.PostAsJsonAsync("/api/v1/usuarios/invitaciones", new { nombre = "Pending", email, rol = "OFICINA" }, Ct))
            .EnsureSuccessStatusCode();
        using var anonimo = fixture.CrearCliente();

        var login = await anonimo.PostAsJsonAsync("/api/v1/auth/login", new { email, password = "Cualquiera123" }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Invitacion_ElDuenoNoPuedeCrearOtroDuenoNiRepetirCorreos()
    {
        var a = await fixture.CrearEmpresaAsync("Empresa A", Ct);
        var b = await fixture.CrearEmpresaAsync("Empresa B", Ct);
        using var dueno = await fixture.ClienteDeAsync(a.DuenoEmail, a.DuenoPassword, Ct);

        var comoDueno = await dueno.PostAsJsonAsync("/api/v1/usuarios/invitaciones",
            new { nombre = "Otro dueño", email = $"x.{Guid.NewGuid():N}@pruebas.test", rol = "DUENO" }, Ct);
        var correoDeOtraEmpresa = await dueno.PostAsJsonAsync("/api/v1/usuarios/invitaciones",
            new { nombre = "Copia", email = b.DuenoEmail, rol = "OFICINA" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, comoDueno.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, correoDeOtraEmpresa.StatusCode);
    }

    [Fact]
    public async Task Roles_TecnicoYOficinaNoGestionanUsuarios()
    {
        var empresa = await fixture.CrearEmpresaAsync("Acme Wash", Ct);
        var tecnico = await fixture.CrearUsuarioAsync(empresa, "TECNICO", "ClaveTecnico1", Ct);
        var oficina = await fixture.CrearUsuarioAsync(empresa, "OFICINA", "ClaveOficina1", Ct);
        using var clienteTecnico = await fixture.ClienteDeAsync(tecnico, "ClaveTecnico1", Ct);
        using var clienteOficina = await fixture.ClienteDeAsync(oficina, "ClaveOficina1", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, (await clienteTecnico.GetAsync("/api/v1/usuarios", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await clienteOficina.GetAsync("/api/v1/usuarios", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await clienteOficina.GetAsync("/api/v1/auditoria", Ct)).StatusCode);
    }

    [Fact]
    public async Task Suspension_BloqueaElInicioDeSesionYLaReactivacionLoDevuelve()
    {
        var empresa = await fixture.CrearEmpresaAsync("Acme Wash", Ct);
        using var admin = await fixture.ClienteSuperAdminAsync(Ct);
        using var anonimo = fixture.CrearCliente();
        var credenciales = new { email = empresa.DuenoEmail, password = empresa.DuenoPassword };

        (await admin.PostAsync($"/api/v1/admin/empresas/{empresa.TenantId}/suspender", null, Ct)).EnsureSuccessStatusCode();
        var suspendida = await anonimo.PostAsJsonAsync("/api/v1/auth/login", credenciales, Ct);
        (await admin.PostAsync($"/api/v1/admin/empresas/{empresa.TenantId}/reactivar", null, Ct)).EnsureSuccessStatusCode();
        var reactivada = await anonimo.PostAsJsonAsync("/api/v1/auth/login", credenciales, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, suspendida.StatusCode);
        Assert.Equal("auth.empresa_inactiva", await CodigoAsync(suspendida));
        Assert.Equal(HttpStatusCode.OK, reactivada.StatusCode);
    }

    [Fact]
    public async Task Empresas_SoloElSuperAdminLasListaConSuEstadoYUsuarios()
    {
        var empresa = await fixture.CrearEmpresaAsync("Acme Wash", Ct);
        await fixture.CrearUsuarioAsync(empresa, "TECNICO", "ClaveTecnico1", Ct);
        using var admin = await fixture.ClienteSuperAdminAsync(Ct);
        using var dueno = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);

        using var json = JsonDocument.Parse(await admin.GetStringAsync("/api/v1/admin/empresas", Ct));
        var fila = json.RootElement.EnumerateArray().Single(e => e.GetProperty("id").GetGuid() == empresa.TenantId);

        Assert.Equal("activo", fila.GetProperty("estado").GetString());
        Assert.Equal("STARTER", fila.GetProperty("plan").GetString());
        Assert.Equal(2, fila.GetProperty("usuarios").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await dueno.GetAsync("/api/v1/admin/empresas", Ct)).StatusCode);
    }

    [Fact]
    public async Task Empresa_RechazaEstadoYZonaHorariaInvalidos()
    {
        using var admin = await fixture.ClienteSuperAdminAsync(Ct);

        var respuesta = await admin.PostAsJsonAsync("/api/v1/admin/empresas", new
        {
            nombreComercial = "Bad Data Wash", estadoEeuu = "Florida", zonaHoraria = "Mars/Olympus",
            duenoNombre = "X", duenoEmail = $"x.{Guid.NewGuid():N}@pruebas.test", duenoPassword = "Clave12345",
        }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Idioma_ElUsuarioLoCambiaYQuedaEnSuToken()
    {
        var empresa = await fixture.CrearEmpresaAsync("Acme Wash", Ct);
        using (var dueno = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct))
        {
            Assert.Equal(HttpStatusCode.OK, (await dueno.PutAsJsonAsync("/api/v1/auth/yo/idioma", new { idioma = "es" }, Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await dueno.PutAsJsonAsync("/api/v1/auth/yo/idioma", new { idioma = "fr" }, Ct)).StatusCode);
        }

        using var nuevaSesion = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);
        using var yo = JsonDocument.Parse(await nuevaSesion.GetStringAsync("/api/v1/auth/yo", Ct));

        Assert.Equal("es", yo.RootElement.GetProperty("idioma").GetString());
    }

    private static async Task<string?> CodigoAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return json.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }
}
