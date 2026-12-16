# Imagen de la API y paquete de migraciones (EF Core bundle).
#   docker build -f backend/Dockerfile -t exteriores-api backend
#   docker build -f backend/Dockerfile --target migrador -t exteriores-migrador backend

# ---------- Compilación ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Primero solo los proyectos, para aprovechar la caché de "restore".
COPY Directory.Build.props Directory.Packages.props dotnet-tools.json ./
COPY src/SharedKernel/Exteriores.SharedKernel.csproj src/SharedKernel/
COPY src/SharedKernel.Infrastructure/Exteriores.SharedKernel.Infrastructure.csproj src/SharedKernel.Infrastructure/
COPY src/Modules/Plataforma/Exteriores.Plataforma.Domain/Exteriores.Plataforma.Domain.csproj src/Modules/Plataforma/Exteriores.Plataforma.Domain/
COPY src/Modules/Plataforma/Exteriores.Plataforma.Application/Exteriores.Plataforma.Application.csproj src/Modules/Plataforma/Exteriores.Plataforma.Application/
COPY src/Modules/Plataforma/Exteriores.Plataforma.Infrastructure/Exteriores.Plataforma.Infrastructure.csproj src/Modules/Plataforma/Exteriores.Plataforma.Infrastructure/
COPY src/Modules/Clientes/Exteriores.Clientes.Domain/Exteriores.Clientes.Domain.csproj src/Modules/Clientes/Exteriores.Clientes.Domain/
COPY src/Modules/Clientes/Exteriores.Clientes.Application/Exteriores.Clientes.Application.csproj src/Modules/Clientes/Exteriores.Clientes.Application/
COPY src/Modules/Clientes/Exteriores.Clientes.Infrastructure/Exteriores.Clientes.Infrastructure.csproj src/Modules/Clientes/Exteriores.Clientes.Infrastructure/
COPY src/Api/Exteriores.Api.csproj src/Api/
RUN dotnet restore src/Api/Exteriores.Api.csproj && dotnet tool restore

COPY . .
RUN dotnet publish src/Api/Exteriores.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# Paquetes autocontenidos que aplican las migraciones de cada módulo. Necesita la cadena de conexión
# del administrador solo al ejecutarse; aquí se pone una ficticia porque la fábrica de diseño la exige.
ENV ConnectionStrings__ExterioresMigraciones="Host=localhost;Database=x;Username=x;Password=x"
RUN dotnet ef migrations bundle --self-contained -r linux-x64 \
      --project src/Modules/Plataforma/Exteriores.Plataforma.Infrastructure \
      --startup-project src/Api --context PlataformaDbContext -o /migraciones/plataforma \
 && dotnet ef migrations bundle --self-contained -r linux-x64 \
      --project src/Modules/Clientes/Exteriores.Clientes.Infrastructure \
      --startup-project src/Api --context ClientesDbContext -o /migraciones/clientes

# ---------- Migraciones ----------
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS migrador
WORKDIR /migraciones
COPY --from=build /migraciones/ ./
USER app
# Plataforma va primero (crea tenants y las funciones de RLS); los módulos nuevos se agregan después.
ENTRYPOINT ["/bin/sh", "-c", "./plataforma --connection \"$ConnectionStrings__ExterioresMigraciones\" && ./clientes --connection \"$ConnectionStrings__ExterioresMigraciones\""]

# ---------- API ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_gcServer=0
EXPOSE 8080
USER app
# Sin HEALTHCHECK de Docker (la imagen no trae curl): Caddy y el monitor externo revisan /salud.
ENTRYPOINT ["dotnet", "Exteriores.Api.dll"]
