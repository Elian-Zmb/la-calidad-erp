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

## Configuración de secretos (no commitear credenciales)

La cadena de conexión y credenciales de PostgreSQL/MongoDB **NO** se guardan en `appsettings.json`. Usa `dotnet user-secrets`.

### Web (`src/LaCalidad.Web`)

#### Local (red local)

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=192.168.0.10;Port=5432;Database=la_calidad_db;Username=USUARIO;Password=CLAVE" --project src/LaCalidad.Web/LaCalidad.Web.csproj
dotnet user-secrets set "MongoDb:ConnectionString" "mongodb://USUARIO:CLAVE@192.168.0.10:27017/?authSource=admin" --project src/LaCalidad.Web/LaCalidad.Web.csproj
dotnet user-secrets set "MongoDb:DatabaseName" "la_calidad_nosql" --project src/LaCalidad.Web/LaCalidad.Web.csproj
```

#### Remoto (Tailscale)

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=100.104.24.27;Port=5432;Database=la_calidad_db;Username=USUARIO;Password=CLAVE" --project src/LaCalidad.Web/LaCalidad.Web.csproj
dotnet user-secrets set "MongoDb:ConnectionString" "mongodb://USUARIO:CLAVE@100.104.24.27:27017/?authSource=admin" --project src/LaCalidad.Web/LaCalidad.Web.csproj
dotnet user-secrets set "MongoDb:DatabaseName" "la_calidad_nosql" --project src/LaCalidad.Web/LaCalidad.Web.csproj
```

MongoDB es opcional: si `MongoDb:ConnectionString` queda vacía, el sistema transaccional PostgreSQL sigue funcionando y la persistencia NoSQL se omite con advertencia en logs.

### ETL (`src/LaCalidad.ETL`)

El ETL lee `appsettings.json` + user-secrets + variables de entorno. La cadena de PostgreSQL es obligatoria; MongoDB es opcional (si no está disponible, el ETL marca la ejecución como `Parcial` y carga solo datos PostgreSQL).

#### Local (red local)

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=192.168.0.10;Port=5432;Database=la_calidad_db;Username=USUARIO;Password=CLAVE" --project src/LaCalidad.ETL/LaCalidad.ETL.csproj
dotnet user-secrets set "MongoDb:ConnectionString" "mongodb://USUARIO:CLAVE@192.168.0.10:27017/?authSource=admin" --project src/LaCalidad.ETL/LaCalidad.ETL.csproj
dotnet user-secrets set "MongoDb:DatabaseName" "la_calidad_nosql" --project src/LaCalidad.ETL/LaCalidad.ETL.csproj
```

#### Remoto (Tailscale)

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=100.104.24.27;Port=5432;Database=la_calidad_db;Username=USUARIO;Password=CLAVE" --project src/LaCalidad.ETL/LaCalidad.ETL.csproj
dotnet user-secrets set "MongoDb:ConnectionString" "mongodb://USUARIO:CLAVE@100.104.24.27:27017/?authSource=admin" --project src/LaCalidad.ETL/LaCalidad.ETL.csproj
dotnet user-secrets set "MongoDb:DatabaseName" "la_calidad_nosql" --project src/LaCalidad.ETL/LaCalidad.ETL.csproj
```

#### Ejecutar ETL

```powershell
dotnet run --project src/LaCalidad.ETL/LaCalidad.ETL.csproj
```

El proceso crea (si no existen) el esquema/tablas `analytics.*`, extrae PostgreSQL+MongoDB, valida/calcula métricas, carga con UPSERT idempotente y registra la ejecución en `analytics.etl_ejecuciones_log`.
## Pruebas y CI

### Backend (.NET)

```powershell
dotnet test LaCalidad.sln
```

### Frontend (Vite/Vitest)

```powershell
cd src/LaCalidad.Web/ClientApp
npm test
npm run build
```

### GitHub Actions (.github/workflows/ci.yml)

Pipeline en push y pull_request sobre main con 2 jobs paralelos:
- **backend-dotnet** (ubuntu-latest): checkout -> setup-dotnet 10.0.x -> dotnet restore -> dotnet build --no-restore -> dotnet test tests/LaCalidad.Web.Tests/LaCalidad.Web.Tests.csproj --no-build --verbosity normal.
- **frontend-vite** (ubuntu-latest, src/LaCalidad.Web/ClientApp): checkout -> setup-node 22 (cache npm) -> 
pm ci -> 
pm test (Vitest) -> 
pm run build (Vite).
## Prueba de carga y benchmark (`tools/LaCalidad.LoadTest`)

Herramienta de consola para carga masiva (1M+) y benchmark de consultas LINQ/SQL sobre PostgreSQL.

### Configurar secretos (misma BD que Web/ETL)

#### Local

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=192.168.0.10;Port=5432;Database=la_calidad_db;Username=USUARIO;Password=CLAVE" --project tools/LaCalidad.LoadTest/LaCalidad.LoadTest.csproj
```

#### Remoto (Tailscale)

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=100.104.24.27;Port=5432;Database=la_calidad_db;Username=USUARIO;Password=CLAVE" --project tools/LaCalidad.LoadTest/LaCalidad.LoadTest.csproj
```

### Uso

```powershell
# Carga masiva (COPY BINARY): 1,000,000 movimientos + 100,000 ventas + 200,000 detalles (1.3M total)
dotnet run --project tools/LaCalidad.LoadTest/LaCalidad.LoadTest.csproj -c Release -- --seed

# Ajustar cantidades
dotnet run --project tools/LaCalidad.LoadTest/LaCalidad.LoadTest.csproj -c Release -- --seed --movimientos 1000000 --ventas 100000

# Benchmark (1 warmup + promedio de 3 corridas) + EXPLAIN (ANALYZE, BUFFERS)
dotnet run --project tools/LaCalidad.LoadTest/LaCalidad.LoadTest.csproj -c Release -- --benchmark

# Limpieza segura (solo registros LOADTEST)
dotnet run --project tools/LaCalidad.LoadTest/LaCalidad.LoadTest.csproj -c Release -- --cleanup
```

Notas:
- `--seed` etiqueta datos con `MovimientosInventario.Referencia = 'LOADTEST-BULK'` y `Ventas.Observaciones = 'LOADTEST'` / `NumeroComprobante = 'LT-...'`.
- Al finalizar seed/cleanup ejecuta `ANALYZE` sobre `MovimientosInventario`, `Ventas` y `DetallesVenta`.
- `--cleanup` elimina solo registros etiquetados como LOADTEST (no toca datos operativos reales).
## Sesión (estado en servidor)
`UserSessionService` centraliza el acceso tipado a `ISession` para:
- `SucursalActivaId`
- `CarritoVenta`
- `PreferenciasNavegacion`
- `BorradorOperacion`
- `UltimaVentaId`

La sesión usa `DistributedMemoryCache` con `IdleTimeout` de 30 minutos, cookie `HttpOnly` y `IsEssential`.




