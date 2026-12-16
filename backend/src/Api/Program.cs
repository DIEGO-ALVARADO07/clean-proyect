using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Exteriores.Api.Correo;
using Exteriores.Api.Endpoints;
using Exteriores.Api.Seguridad;
using Exteriores.Clientes.Application;
using Exteriores.Clientes.Infrastructure;
using Exteriores.Plataforma.Application;
using Exteriores.Plataforma.Application.Abstractions;
using Exteriores.Plataforma.Infrastructure;
using Exteriores.Plataforma.Infrastructure.Persistence;
using Exteriores.SharedKernel.Application;
using Exteriores.SharedKernel.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ---------- Configuración y secretos ----------
// Nada sensible vive en appsettings: en desarrollo viene de "dotnet user-secrets" y en
// producción de variables de entorno (ConnectionStrings__Exteriores, Jwt__SigningKey...).
var connectionString = builder.Configuration.GetConnectionString(NpgsqlModuleOptions.ConnectionStringName)
    ?? throw new InvalidOperationException(
        $"Falta la cadena de conexión '{NpgsqlModuleOptions.ConnectionStringName}'. Ver README, sección Backend.");

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Falta la sección 'Jwt' (Jwt:SigningKey es un secreto).");

builder.Services.AddOptions<AppOptions>()
    .Bind(builder.Configuration.GetSection(AppOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, HttpTenantContext>();
builder.Services.AddScoped<IUsuarioActual, HttpUsuarioActual>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddSingleton<IEnlacesApp, EnlacesApp>();
// Por ahora los correos quedan en el log; el proveedor transaccional llega en la Fase 1.
builder.Services.AddSingleton<IEmailSender, CorreoEnLog>();

// ---------- Módulos ----------
// Una conexión por petición compartida por todos los módulos (transacciones entre módulos).
builder.Services.AddExterioresPersistencia(connectionString);
builder.Services.AddPlataformaApplication();
builder.Services.AddPlataformaInfrastructure();
builder.Services.AddClientesApplication();
builder.Services.AddClientesInfrastructure();

// Los enums viajan como texto en minúsculas ("activo", "invitado"), igual que en la base de datos.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower)));

// ---------- Detrás del proxy (Caddy en el VPS) ----------
// La API no se expone a internet: solo Caddy la alcanza por la red interna de Docker. Así se
// confía en X-Forwarded-For/Proto para conocer la IP real (auditoría y límite de intentos).
if (builder.Configuration.GetValue("Proxy:Habilitado", false))
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

// ---------- Seguridad ----------
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // conserva los nombres cortos: sub, role, tenant_id, permiso
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = JwtTokenService.CrearLlave(jwt.SigningKey),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = "name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
builder.Services.AddAuthorization();

// Máximo 10 intentos de login/renovación por minuto por IP (configurable).
var intentosPorMinuto = builder.Configuration.GetValue("Seguridad:LoginIntentosPorMinuto", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthEndpoints.LoginRateLimitPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = intentosPorMinuto, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddProblemDetails();

// Documento OpenAPI (/openapi/v1.json). El frontend generará su cliente TypeScript desde aquí.
builder.Services.AddOpenApi();

// Salud: la API responde y la base de datos está disponible.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<PlataformaDbContext>("postgresql");

var app = builder.Build();

if (app.Configuration.GetValue("Proxy:Habilitado", false)) app.UseForwardedHeaders();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/salud");
app.MapAuthEndpoints();
app.MapPlataformaEndpoints();
app.MapClientesEndpoints();

await SuperAdminInicial.CrearSiFaltaAsync(app);

await app.RunAsync();
