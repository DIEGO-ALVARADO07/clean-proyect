using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Exteriores.Clientes.Infrastructure.Persistence;
using Exteriores.Plataforma.Application.Abstractions;
using Exteriores.Plataforma.Infrastructure.Persistence;
using Exteriores.SharedKernel.Application;
using Exteriores.SharedKernel.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Exteriores.IntegrationTests.ApiFixture))]

namespace Exteriores.IntegrationTests;

/// <summary>
/// Levanta un PostgreSQL 18 temporal en Docker, aplica las migraciones con el administrador
/// y arranca la API real conectada como exteriores_app (sin privilegios, sujeto a RLS).
/// Se comparte entre todas las pruebas del ensamblado.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    public const string SuperAdminEmail = "superadmin@pruebas.test";
    public const string SuperAdminPassword = "SuperAdmin123";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();
    private WebApplicationFactory<Program>? _factory;

    public string AdminConnectionString { get; private set; } = string.Empty;
    public string AppConnectionString { get; private set; } = string.Empty;

    /// <summary>Correos que la API "envió" (se capturan en lugar de enviarse).</summary>
    public CorreosCapturados Correos { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        AdminConnectionString = _postgres.GetConnectionString();

        // Mismo orden que en producción: Plataforma primero (tenants y funciones de RLS).
        await using (var db = new PlataformaDbContext(OpcionesAdmin<PlataformaDbContext>(PlataformaDbContext.Modulo), new TenantContextSistema()))
        {
            await db.Database.MigrateAsync();
        }
        await using (var db = new ClientesDbContext(OpcionesAdmin<ClientesDbContext>(ClientesDbContext.Modulo), new TenantContextSistema()))
        {
            await db.Database.MigrateAsync();
        }

        // La migración crea exteriores_app sin login; aquí se le da contraseña, como haría el servidor.
        var appPassword = $"App{Guid.NewGuid():N}";
        await using (var conn = new NpgsqlConnection(AdminConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand($"ALTER ROLE exteriores_app LOGIN PASSWORD '{appPassword}'", conn);
            await cmd.ExecuteNonQueryAsync();
        }

        AppConnectionString = new NpgsqlConnectionStringBuilder(AdminConnectionString)
        {
            Username = "exteriores_app",
            Password = appPassword,
        }.ConnectionString;

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
        {
            web.UseEnvironment("Testing");
            web.UseSetting("ConnectionStrings:Exteriores", AppConnectionString);
            web.UseSetting("Jwt:SigningKey", Convert.ToBase64String(Guid.NewGuid().ToByteArray()) + Guid.NewGuid().ToString("N"));
            web.UseSetting("SuperAdmin:Email", SuperAdminEmail);
            web.UseSetting("SuperAdmin:Password", SuperAdminPassword);
            web.UseSetting("Seguridad:LoginIntentosPorMinuto", "1000");
            web.UseSetting("App:UrlBase", "https://app.pruebas.test");
            web.ConfigureTestServices(services => services.AddSingleton<IEmailSender>(Correos));
        });
        _ = _factory.Server; // arranca la API (crea el Super Admin inicial)
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null) await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    public HttpClient CrearCliente(string? accessToken = null)
    {
        var client = _factory!.CreateClient();
        if (accessToken is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    /// <summary>DbContext de la API para una empresa dada, conectado como exteriores_app.</summary>
    public PlataformaDbContext CrearDbContextApp(TenantContextBase tenantContext)
    {
        var options = new DbContextOptionsBuilder<PlataformaDbContext>();
        options.UseExterioresNpgsql(AppConnectionString, PlataformaDbContext.Modulo);
        return new PlataformaDbContext(options.Options, tenantContext);
    }

    private DbContextOptions<TContext> OpcionesAdmin<TContext>(string modulo) where TContext : DbContext
    {
        var options = new DbContextOptionsBuilder<TContext>();
        options.UseExterioresNpgsql(AdminConnectionString, modulo);
        return options.Options;
    }

    public async Task<Tokens> LoginAsync(string email, string password, CancellationToken ct)
    {
        using var client = CrearCliente();
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password }, ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Tokens>(ct))!;
    }

    public async Task<HttpClient> ClienteDeAsync(string email, string password, CancellationToken ct) =>
        CrearCliente((await LoginAsync(email, password, ct)).AccessToken);

    public Task<HttpClient> ClienteSuperAdminAsync(CancellationToken ct) => ClienteDeAsync(SuperAdminEmail, SuperAdminPassword, ct);

    /// <summary>Crea una empresa nueva (con su Dueño) usando el Super Admin. Datos únicos por llamada.</summary>
    public async Task<EmpresaPrueba> CrearEmpresaAsync(string nombre, CancellationToken ct)
    {
        using var client = await ClienteSuperAdminAsync(ct);
        var email = $"dueno.{Guid.NewGuid():N}@pruebas.test";
        const string password = "ClaveDueno123";

        var response = await client.PostAsJsonAsync("/api/v1/admin/empresas", new
        {
            nombreComercial = $"{nombre} {Guid.NewGuid():N}",
            estadoEeuu = "FL",
            duenoNombre = $"Owner of {nombre}",
            duenoEmail = email,
            duenoPassword = password,
        }, ct);
        response.EnsureSuccessStatusCode();
        var creada = (await response.Content.ReadFromJsonAsync<EmpresaCreadaDto>(ct))!;
        return new EmpresaPrueba(creada.TenantId, creada.DuenoId, email, password);
    }

    /// <summary>El Dueño invita a un usuario con el rol dado y este acepta con la contraseña indicada.</summary>
    public async Task<string> CrearUsuarioAsync(EmpresaPrueba empresa, string rol, string password, CancellationToken ct)
    {
        using var dueno = await ClienteDeAsync(empresa.DuenoEmail, empresa.DuenoPassword, ct);
        var email = $"{rol.ToLowerInvariant()}.{Guid.NewGuid():N}@pruebas.test";
        var invitado = await dueno.PostAsJsonAsync("/api/v1/usuarios/invitaciones", new { nombre = $"Usuario {rol}", email, rol }, ct);
        invitado.EnsureSuccessStatusCode();

        using var anonimo = CrearCliente();
        var aceptada = await anonimo.PostAsJsonAsync("/api/v1/auth/aceptar-invitacion",
            new { token = Correos.TokenDeInvitacion(email), password }, ct);
        aceptada.EnsureSuccessStatusCode();
        return email;
    }
}

/// <summary>Reemplaza el envío de correo: guarda los mensajes para que las pruebas los lean.</summary>
public sealed class CorreosCapturados : IEmailSender
{
    private readonly ConcurrentQueue<CorreoSaliente> _correos = new();

    public Task EnviarAsync(CorreoSaliente correo, CancellationToken ct)
    {
        _correos.Enqueue(correo);
        return Task.CompletedTask;
    }

    public CorreoSaliente UltimoPara(string email) => _correos.Last(c => c.Para == email);

    /// <summary>Saca el token del enlace "aceptar-invitacion?token=..." del último correo enviado a ese destinatario.</summary>
    public string TokenDeInvitacion(string email)
    {
        var texto = UltimoPara(email).Texto;
        const string marca = "aceptar-invitacion?token=";
        var inicio = texto.IndexOf(marca, StringComparison.Ordinal) + marca.Length;
        var fin = texto.IndexOfAny([' ', ')', '\n'], inicio);
        return Uri.UnescapeDataString(texto[inicio..(fin < 0 ? texto.Length : fin)]);
    }
}

public sealed record Tokens(string AccessToken, DateTimeOffset AccessTokenExpiraEn, string RefreshToken, DateTimeOffset RefreshTokenExpiraEn);

public sealed record EmpresaCreadaDto(Guid TenantId, Guid DuenoId);

public sealed record EmpresaPrueba(Guid TenantId, Guid DuenoId, string DuenoEmail, string DuenoPassword);

public sealed record UsuarioDto(Guid Id, Guid? TenantId, string Nombre, string Email, string Idioma, string Estado, List<string> Roles);
