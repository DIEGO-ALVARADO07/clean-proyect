using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Exteriores.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Exteriores.IntegrationTests;

/// <summary>RF-CRM-01 a RF-CRM-06 y RF-CRM-08: clientes, propiedades, ficha técnica y búsqueda.</summary>
public sealed class ClientesTests(ApiFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static object Direccion(string calle = "123 Ocean Dr", string ciudad = "Miami", string zip = "33139") => new
    {
        direccion = calle, ciudad, estado = "fl", codigoPostal = zip, tipo = "residencial", pisos = 2,
    };

    private static object NuevoCliente(string nombre, string? correo = null, string? telefono = null, object? propiedad = null) => new
    {
        cliente = new
        {
            tipo = "persona",
            nombre,
            fuente = "puerta_a_puerta",
            etiquetas = new[] { "VIP", "vip", " Monthly " },
            contactos = new object?[]
            {
                correo is null ? null : new { canal = "correo", valor = correo },
                telefono is null ? null : new { canal = "telefono", valor = telefono, admiteSms = true, etiqueta = "Cell" },
            }.Where(c => c is not null),
        },
        propiedad,
    };

    private static async Task<ClientePrueba> CrearClienteAsync(HttpClient client, object datos)
    {
        var response = await client.PostAsJsonAsync("/api/v1/clientes", datos, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ClientePrueba>(Ct))!;
    }

    [Fact]
    public async Task CrearCliente_ConPropiedad_NormalizaContactosYEtiquetas()
    {
        var empresa = await fixture.CrearEmpresaAsync("CRM", Ct);
        using var dueno = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);

        var creado = await CrearClienteAsync(dueno,
            NuevoCliente("Jane Smith", " Jane@Example.COM ", "(305) 555-1234", Direccion()));

        Assert.Equal("puerta_a_puerta", creado.Fuente);
        Assert.Equal(["VIP", "Monthly"], creado.Etiquetas);
        Assert.Contains(creado.Contactos, c => c.Canal == "correo" && c.Valor == "jane@example.com" && c.Principal);
        Assert.Contains(creado.Contactos, c => c.Canal == "telefono" && c.Valor == "+13055551234" && c.AdmiteSms);
        var propiedad = Assert.Single(creado.Propiedades);
        Assert.Equal("FL", propiedad.Estado);
        Assert.Equal("dueno", propiedad.Rol);
        Assert.True(propiedad.FacturarA);
    }

    [Fact]
    public async Task CrearCliente_ConDatosInvalidos_Responde400ConCodigo()
    {
        var empresa = await fixture.CrearEmpresaAsync("CRM", Ct);
        using var dueno = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);

        var telefonoMalo = await dueno.PostAsJsonAsync("/api/v1/clientes", NuevoCliente("Bad Phone", telefono: "555-12"), Ct);
        var estadoMalo = await dueno.PostAsJsonAsync("/api/v1/clientes", NuevoCliente("Bad State", propiedad: new
        {
            direccion = "1 Main St", ciudad = "Nowhere", estado = "XX", codigoPostal = "12345",
        }), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, telefonoMalo.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, estadoMalo.StatusCode);
        Assert.Equal("cliente.datos", await CodigoAsync(estadoMalo));
    }

    [Fact]
    public async Task Buscar_PorNombreCorreoTelefonoODireccion()
    {
        var empresa = await fixture.CrearEmpresaAsync("CRM", Ct);
        using var dueno = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);
        var maria = await CrearClienteAsync(dueno,
            NuevoCliente("María López", "maria@correo.test", "786-555-9876", Direccion("88 Palm Ave", "Tampa", "33602")));
        await CrearClienteAsync(dueno, NuevoCliente("Robert Brown", "rob@correo.test", "4075550000"));

        foreach (var texto in new[] { "maría", "MARIA@CORREO", "(786) 555", "palm ave", "tampa", "33602" })
        {
            var pagina = await BuscarAsync(dueno, texto);
            var item = Assert.Single(pagina.Items);
            Assert.Equal(maria.Id, item.Id);
            Assert.Equal("+17865559876", item.Telefono);
            Assert.Equal(1, item.Propiedades);
        }
    }

    [Fact]
    public async Task Archivar_OcultaDelListadoPorDefecto()
    {
        var empresa = await fixture.CrearEmpresaAsync("CRM", Ct);
        using var dueno = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);
        var cliente = await CrearClienteAsync(dueno, NuevoCliente("Old Customer"));

        (await dueno.PostAsync($"/api/v1/clientes/{cliente.Id}/archivar", null, Ct)).EnsureSuccessStatusCode();

        Assert.Empty((await BuscarAsync(dueno, "Old Customer")).Items);
        var archivados = await dueno.GetFromJsonAsync<PaginaPrueba<ClienteResumenPrueba>>("/api/v1/clientes?activo=false", Ct);
        Assert.Contains(archivados!.Items, c => c.Id == cliente.Id);
    }

    [Fact]
    public async Task Propiedad_FichaTecnicaSeEditaConservandoIds()
    {
        var empresa = await fixture.CrearEmpresaAsync("CRM", Ct);
        using var dueno = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);
        var cliente = await CrearClienteAsync(dueno, NuevoCliente("Tech Sheet", propiedad: Direccion()));
        var id = cliente.Propiedades[0].Id;

        var primera = await ActualizarFichaAsync(dueno, id,
            [new { tipo = "entrada", material = "concreto", medida = 640.5, unidad = "pie2" },
             new { tipo = "techo", material = "teja_asfaltica", medida = 2100, unidad = "pie2" }],
            [new { tipo = "acceso", texto = "Gate code 4512", sensible = true }]);
        Assert.Equal(2, primera.Superficies.Count);
        var entrada = primera.Superficies.Single(s => s.Tipo == "entrada");

        // Se edita la entrada, se quita el techo y se agrega la cerca.
        var segunda = await ActualizarFichaAsync(dueno, id,
            [new { id = entrada.Id, tipo = "entrada", material = "concreto", medida = 700, unidad = "pie2" },
             new { tipo = "cerca", material = "vinilo", medida = 120, unidad = "pie_lineal" }],
            [.. primera.Notas.Select(n => new { id = n.Id, tipo = n.Tipo, texto = n.Texto, sensible = n.Sensible })]);

        Assert.Equal(2, segunda.Superficies.Count);
        Assert.Equal(700m, segunda.Superficies.Single(s => s.Id == entrada.Id).Medida);
        Assert.DoesNotContain(segunda.Superficies, s => s.Tipo == "techo");
        Assert.Contains(segunda.Superficies, s => s.Tipo == "cerca" && s.Unidad == "pie_lineal");
        var nota = Assert.Single(segunda.Notas);
        Assert.Equal("Gate code 4512", nota.Texto); // el Dueño gestiona clientes: ve las notas sensibles
    }

    [Fact]
    public async Task Propiedad_SiempreHayUnSoloClienteParaFacturar()
    {
        var empresa = await fixture.CrearEmpresaAsync("CRM", Ct);
        using var dueno = await fixture.ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, Ct);
        var owner = await CrearClienteAsync(dueno, NuevoCliente("Landlord", propiedad: Direccion()));
        var manager = await CrearClienteAsync(dueno, NuevoCliente("Property Manager LLC"));
        var id = owner.Propiedades[0].Id;

        var vinculada = await dueno.PutAsJsonAsync($"/api/v1/propiedades/{id}/clientes/{manager.Id}",
            new { rol = "administrador", facturarA = true }, Ct);
        var propiedad = (await vinculada.Content.ReadFromJsonAsync<PropiedadPrueba>(Ct))!;
        Assert.Equal(2, propiedad.Clientes.Count);
        Assert.Equal(manager.Id, Assert.Single(propiedad.Clientes, c => c.FacturarA).ClienteId);

        // Al quitar al que factura, la factura pasa al que queda; el último no se puede quitar.
        var sinManager = await dueno.DeleteAsync($"/api/v1/propiedades/{id}/clientes/{manager.Id}", Ct);
        var restante = Assert.Single((await sinManager.Content.ReadFromJsonAsync<PropiedadPrueba>(Ct))!.Clientes);
        Assert.True(restante.FacturarA);

        var ultimo = await dueno.DeleteAsync($"/api/v1/propiedades/{id}/clientes/{owner.Id}", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, ultimo.StatusCode);
    }

    [Fact]
    public async Task Permisos_OficinaGestionaYTecnicoNoVeClientes()
    {
        var empresa = await fixture.CrearEmpresaAsync("CRM", Ct);
        const string password = "ClaveUsuario123";
        var oficina = await fixture.CrearUsuarioAsync(empresa, "OFICINA", password, Ct);
        var tecnico = await fixture.CrearUsuarioAsync(empresa, "TECNICO", password, Ct);

        using var clienteOficina = await fixture.ClienteDeAsync(oficina, password, Ct);
        using var clienteTecnico = await fixture.ClienteDeAsync(tecnico, password, Ct);

        await CrearClienteAsync(clienteOficina, NuevoCliente("Office Created"));
        Assert.Equal(HttpStatusCode.Forbidden, (await clienteTecnico.GetAsync("/api/v1/clientes", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await clienteTecnico.PostAsJsonAsync("/api/v1/clientes", NuevoCliente("Nope"), Ct)).StatusCode);
    }

    [Fact]
    public async Task Aislamiento_UnaEmpresaNoVeNiEditaClientesDeOtra()
    {
        var a = await fixture.CrearEmpresaAsync("Empresa A", Ct);
        var b = await fixture.CrearEmpresaAsync("Empresa B", Ct);
        using var duenoA = await fixture.ClienteDeAsync(a.DuenoEmail, a.DuenoPassword, Ct);
        using var duenoB = await fixture.ClienteDeAsync(b.DuenoEmail, b.DuenoPassword, Ct);
        var deA = await CrearClienteAsync(duenoA, NuevoCliente("Secret Customer", "secret@a.test", propiedad: Direccion()));

        Assert.Empty((await BuscarAsync(duenoB, "Secret Customer")).Items);
        Assert.Equal(HttpStatusCode.NotFound, (await duenoB.GetAsync($"/api/v1/clientes/{deA.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await duenoB.GetAsync($"/api/v1/propiedades/{deA.Propiedades[0].Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await duenoB.PutAsJsonAsync($"/api/v1/clientes/{deA.Id}", new { tipo = "persona", nombre = "Hacked" }, Ct)).StatusCode);

        // B no puede colgar una propiedad suya de un cliente de A.
        var ajena = await duenoB.PostAsJsonAsync("/api/v1/propiedades",
            new { clienteId = deA.Id, propiedad = Direccion() }, Ct);
        Assert.Equal(HttpStatusCode.NotFound, ajena.StatusCode);
    }

    [Fact]
    public async Task Rls_ProtegeLasTablasDeClientesEnLaBase()
    {
        var a = await fixture.CrearEmpresaAsync("Empresa A", Ct);
        var b = await fixture.CrearEmpresaAsync("Empresa B", Ct);
        using var duenoB = await fixture.ClienteDeAsync(b.DuenoEmail, b.DuenoPassword, Ct);
        var deB = await CrearClienteAsync(duenoB, NuevoCliente("Customer of B", "b@b.test", propiedad: Direccion()));

        // Sin empresa en la sesión, exteriores_app no ve ninguna fila de las tablas del módulo.
        await using (var conn = new NpgsqlConnection(fixture.AppConnectionString))
        {
            await conn.OpenAsync(Ct);
            foreach (var tabla in new[] { "clientes", "contactos_cliente", "propiedades", "clientes_propiedades" })
            {
                await using var cmd = new NpgsqlCommand($"SELECT count(*) FROM {tabla}", conn);
                Assert.Equal(0L, (long)(await cmd.ExecuteScalarAsync(Ct))!);
            }
        }

        await using var db = fixture.CrearDbContextApp(new TenantContextSistema(a.TenantId));
        Assert.Equal(0, await db.Database.ExecuteSqlAsync($"UPDATE clientes SET nombre = 'Hacked' WHERE id = {deB.Id}", Ct));
        Assert.Equal(0, await db.Database.ExecuteSqlAsync($"DELETE FROM contactos_cliente WHERE cliente_id = {deB.Id}", Ct));

        var error = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlAsync(
            $"INSERT INTO clientes (id, tenant_id, tipo, nombre, fuente, etiquetas, activo, creado_en) VALUES ({Guid.CreateVersion7()}, {b.TenantId}, 'persona', 'Intruder', 'otro', '{{}}', true, now())",
            Ct));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    private static async Task<PropiedadPrueba> ActualizarFichaAsync(HttpClient client, Guid id, object[] superficies, object[] notas)
    {
        var response = await client.PutAsJsonAsync($"/api/v1/propiedades/{id}",
            new { propiedad = Direccion(), superficies, notas }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PropiedadPrueba>(Ct))!;
    }

    private static async Task<PaginaPrueba<ClienteResumenPrueba>> BuscarAsync(HttpClient client, string texto) =>
        (await client.GetFromJsonAsync<PaginaPrueba<ClienteResumenPrueba>>(
            $"/api/v1/clientes?buscar={Uri.EscapeDataString(texto)}", Ct))!;

    private static async Task<string?> CodigoAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return json.RootElement.GetProperty("code").GetString();
    }
}

public sealed record PaginaPrueba<T>(List<T> Items, int Numero, int Tamano, int Total);

public sealed record ContactoPrueba(Guid Id, string Canal, string Valor, bool Principal, bool AdmiteSms, string? Etiqueta);

public sealed record PropiedadDeClientePrueba(Guid Id, string Direccion, string Estado, string Rol, bool FacturarA);

public sealed record ClientePrueba(
    Guid Id, string Nombre, string Fuente, List<string> Etiquetas, List<ContactoPrueba> Contactos,
    List<PropiedadDeClientePrueba> Propiedades);

public sealed record ClienteResumenPrueba(Guid Id, string Nombre, string? Correo, string? Telefono, int Propiedades, bool Activo);

public sealed record ClienteVinculadoPrueba(Guid ClienteId, string Nombre, string Rol, bool FacturarA);

public sealed record SuperficiePrueba(Guid Id, string Tipo, string? Material, decimal? Medida, string Unidad);

public sealed record NotaPrueba(Guid Id, string Tipo, string? Texto, bool Sensible);

public sealed record PropiedadPrueba(
    Guid Id, List<ClienteVinculadoPrueba> Clientes, List<SuperficiePrueba> Superficies, List<NotaPrueba> Notas);
