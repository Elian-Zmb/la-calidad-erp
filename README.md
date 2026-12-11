# Tercena "La Calidad" — ERP (Fase 1)

Solución base en **.NET 10** para el ERP interno de Tercena La Calidad. Esta entrega incluye la inicialización de la solución, Identity privado con roles, sesión de usuario, layout corporativo tipo dashboard y la migración inicial de Identity (sin aplicar a BD).

## Estructura de la solución

```text
LaCalidad.sln
src/
  LaCalidad.Web/   # ASP.NET Core MVC (net10.0) - UI, Identity, sesión, dominio (próximo paso)
  LaCalidad.ETL/   # Console App (net10.0) - placeholder limpio para Fase 2
  LaCalidad.IA/    # Class Library (net10.0) - contrato inicial para recomendador (Fase 3)
```

### Puntos clave (Web)
- `Data/ApplicationDbContext.cs`: DbContext del dominio (vacío, listo para entidades).
- `Data/ApplicationIdentityContext.cs`: DbContext de ASP.NET Core Identity.
- `Data/Migrations/Identity/`: migración inicial de Identity (`InicioIdentity`).
- `Security/IdentitySeed.cs`: seed de roles y usuario administrador inicial (solo `Development`).
- `Services/UserSessionService.cs`: acceso tipado a `ISession` (sucursal activa, carrito, preferencias, borrador, última venta).
- `Views/Shared/_Layout.cshtml`: dashboard con sidebar fija, topbar y toggle claro/oscuro.
- `wwwroot/css/site.css`: paleta corporativa (borgoña `#6B1D2A`, dorado `#C9A24D`, gris pizarra `#161D26`).

## Requisitos
- .NET SDK 10.0.x
- PostgreSQL (accesible por red local o Tailscale)
- `dotnet-ef` (herramienta EF Core)

## Configuración de secretos (User Secrets)

El proyecto Web ya tiene `UserSecretsId` inicializado. **No se deben guardar credenciales reales en `appsettings.json`** (`ConnectionStrings:DefaultConnection` se deja vacío como plantilla).

Ejecutar los comandos desde la raíz del repositorio (o ajustar la ruta del proyecto):

### Opción A — Red local (PostgreSQL en `192.168.0.10`)

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=192.168.0.10;Port=5432;Database=lacalidad_erp;Username=postgres;Password=<TU_PASSWORD>" --project src/LaCalidad.Web/LaCalidad.Web.csproj

dotnet user-secrets set "BootstrapAdmin:Email" "admin@lacalidad.local" --project src/LaCalidad.Web/LaCalidad.Web.csproj
dotnet user-secrets set "BootstrapAdmin:Password" "<PASSWORD_SEGURA>" --project src/LaCalidad.Web/LaCalidad.Web.csproj
```

### Opción B — Tailscale (PostgreSQL en `100.104.24.27`)

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=100.104.24.27;Port=5432;Database=lacalidad_erp;Username=postgres;Password=<TU_PASSWORD>" --project src/LaCalidad.Web/LaCalidad.Web.csproj

dotnet user-secrets set "BootstrapAdmin:Email" "admin@lacalidad.local" --project src/LaCalidad.Web/LaCalidad.Web.csproj
dotnet user-secrets set "BootstrapAdmin:Password" "<PASSWORD_SEGURA>" --project src/LaCalidad.Web/LaCalidad.Web.csproj
```

> Nota: cambia `<TU_PASSWORD>` y `<PASSWORD_SEGURA>` por valores reales. La contraseña del administrador debe cumplir las políticas de Identity (mayúscula, minúscula, número, símbolo y longitud mínima).

### MongoDB (Persistencia Políglota / NoSQL)

La conexión a MongoDB también se configura por dotnet user-secrets (la sección MongoDb en ppsettings.json deja ConnectionString vacía). Base de datos por defecto: la_calidad_nosql.

#### Opción A - Red local (MongoDB en 192.168.0.10)

`powershell
dotnet user-secrets set "MongoDb:ConnectionString" "mongodb://192.168.0.10:27017" --project src/LaCalidad.Web/LaCalidad.Web.csproj
dotnet user-secrets set "MongoDb:DatabaseName" "la_calidad_nosql" --project src/LaCalidad.Web/LaCalidad.Web.csproj
`

#### Opción B - Tailscale (MongoDB en 100.104.24.27)

`powershell
dotnet user-secrets set "MongoDb:ConnectionString" "mongodb://100.104.24.27:27017" --project src/LaCalidad.Web/LaCalidad.Web.csproj
dotnet user-secrets set "MongoDb:DatabaseName" "la_calidad_nosql" --project src/LaCalidad.Web/LaCalidad.Web.csproj
`

> Si MongoDB usa autenticación, incluir credenciales en la cadena (ej. mongodb://usuario:password@host:27017/?authSource=admin). Si la cadena está vacía o Mongo no responde, la app continúa funcionando (persistencia NoSQL resiliente con warning en logs).
## Migraciones EF Core (Identity)

La migración inicial ya fue generada. Para aplicarla a la base de datos configurada en user-secrets:

```powershell
dotnet ef database update --context ApplicationIdentityContext --project src/LaCalidad.Web/LaCalidad.Web.csproj
```

Comando usado para generar la migración inicial (referencia):

```powershell
dotnet ef migrations add InicioIdentity --context ApplicationIdentityContext --output-dir Data/Migrations/Identity --project src/LaCalidad.Web/LaCalidad.Web.csproj
```

## Ejecución

```powershell
dotnet build LaCalidad.sln
dotnet run --project src/LaCalidad.Web/LaCalidad.Web.csproj
```

## Seguridad y acceso
- Registro público **deshabilitado**: `/Identity/Account/Register` redirige a `/Identity/Account/Login`.
- Roles sembrados (Development): `Administrador`, `CajeroVendedor`, `BodegueroProduccion`.
- El usuario administrador inicial se crea solo si `BootstrapAdmin:Email` y `BootstrapAdmin:Password` están configurados en user-secrets.

## Sesión (estado en servidor)
`UserSessionService` centraliza el acceso tipado a `ISession` para:
- `SucursalActivaId`
- `CarritoVenta`
- `PreferenciasNavegacion`
- `BorradorOperacion`
- `UltimaVentaId`

La sesión usa `DistributedMemoryCache` con `IdleTimeout` de 30 minutos, cookie `HttpOnly` y `IsEssential`.

