# Pedidos API — Backend (.NET 8)

API REST para la gestión de **Pedidos** con autenticación **JWT**, construida con **Clean Architecture**, principios **SOLID**, **Entity Framework Core** sobre **SQL Server** y patrones de **seguridad y resiliencia** (rate limiting, retry, circuit breaker y timeout con Polly).

> Reto Técnico Fullstack Senior (.NET + React). El frontend está en `../RetoPedidos-Frontend` y los scripts de base de datos en `../RetoPedidos-BaseDeDatos`.

---

## Tabla de contenido

1. [Stack](#stack)
2. [Arquitectura](#arquitectura)
3. [Requisitos](#requisitos)
4. [Puesta en marcha](#puesta-en-marcha)
5. [Configuración](#configuración)
6. [Endpoints](#endpoints)
7. [Seguridad](#seguridad)
8. [Resiliencia](#resiliencia)
9. [Reglas de negocio](#reglas-de-negocio)
10. [Manejo de errores y logging](#manejo-de-errores-y-logging)
11. [Pruebas](#pruebas)
12. [Decisiones técnicas](#decisiones-técnicas)

---

## Stack

| Área | Tecnología |
|---|---|
| Runtime | .NET 8 (ASP.NET Core Web API, controladores) |
| Persistencia | SQL Server 2019+ · Entity Framework Core 8 · migraciones automáticas al iniciar |
| Seguridad | JWT Bearer (HMAC-SHA256) · BCrypt para contraseñas · autorización por roles/políticas |
| Resiliencia | Polly v8 (Retry exponencial con jitter → Circuit Breaker → Timeout) · Rate Limiting nativo de ASP.NET Core |
| Validación | FluentValidation |
| Logging | Serilog (consola + archivo JSON estructurado) |
| Documentación | Swagger / OpenAPI con soporte de token Bearer |
| Pruebas | xUnit · Moq · FluentAssertions |

## Arquitectura

```
┌──────────────────────────────────────────────────────────────────┐
│ Pedidos.Api              Controladores, middleware, JWT, rate    │
│ (Presentación)           limiting, Swagger, manejo global errores│
└───────────────┬──────────────────────────────────────────────────┘
                │ depende de
┌───────────────▼──────────────────────────────────────────────────┐
│ Pedidos.Infrastructure   EF Core (DbContext, configuraciones,    │
│ (Infraestructura)        migraciones, repositorios, UoW), Polly, │
│                          generador JWT, BCrypt, auditoría        │
└───────────────┬──────────────────────────────────────────────────┘
                │ implementa los puertos de
┌───────────────▼──────────────────────────────────────────────────┐
│ Pedidos.Application      Casos de uso (AuthService,              │
│ (Aplicación)             PedidoService), DTOs, validadores,      │
│                          interfaces (repositorios, seguridad)    │
└───────────────┬──────────────────────────────────────────────────┘
                │ depende de
┌───────────────▼──────────────────────────────────────────────────┐
│ Pedidos.Domain           Entidades (Pedido, Usuario), enums,     │
│ (Dominio)                invariantes y excepciones de dominio    │
└──────────────────────────────────────────────────────────────────┘
```

- **Regla de dependencia**: las capas internas no conocen a las externas. `Domain` no tiene dependencias; `Application` define *puertos* (`IPedidoRepository`, `IUnitOfWork`, `IJwtTokenGenerator`, `IPasswordHasher`, `ICurrentUserService`) que `Infrastructure` y `Api` implementan.
- **Inyección de dependencias**: cada capa expone su registro (`AddApplication()`, `AddInfrastructure()`, `AddApiServices()`).
- **SOLID**: servicios con una única responsabilidad, validadores separados, abstracciones para persistencia/seguridad (DIP), validador base reutilizable para crear/actualizar (OCP/DRY).
- **Modelo de dominio rico**: `Pedido` protege sus invariantes (total > 0, longitudes, eliminación lógica) mediante métodos (`Crear`, `Actualizar`, `Eliminar`, `Restaurar`) en lugar de setters públicos.

### Estructura

```
RetoPedidos-Backend/
├── Pedidos.sln
├── Directory.Build.props            # Configuración común (net8.0, nullable, docs XML)
├── global.json                      # Fija el SDK .NET 8
├── postman/Pedidos.postman_collection.json
├── src/
│   ├── Pedidos.Domain/              # Entities, Enums, Exceptions, Common
│   ├── Pedidos.Application/         # Auth/, Pedidos/, Abstractions/, Common/
│   ├── Pedidos.Infrastructure/      # Persistence/ (DbContext, Configurations, Migrations,
│   │                                #   Repositories, Interceptors, Seed), Resilience/, Security/
│   └── Pedidos.Api/                 # Controllers/, Middleware/, Extensions/, Services/, Program.cs
└── tests/
    └── Pedidos.UnitTests/           # Pruebas de dominio y casos de uso
```

## Requisitos

- [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server 2019+ (Express, Developer o LocalDB) con autenticación de Windows, o ajustar la cadena de conexión
- (Opcional) `dotnet-ef` para administrar migraciones: `dotnet tool install --global dotnet-ef --version 8.0.11`

## Puesta en marcha

### 1. Base de datos

Hay dos alternativas (son equivalentes y compatibles entre sí):

- **A. Scripts SQL** (recomendado para revisar el modelo): ejecutar `../RetoPedidos-BaseDeDatos/ejecutar_scripts.ps1` (ver el README de esa carpeta).
- **B. Migraciones automáticas**: no hacer nada. Al iniciar, la API ejecuta `Database.MigrateAsync()`, crea la base `PedidosDB`, sus tablas y los datos semilla.

Los scripts registran la migración en `__EFMigrationsHistory`, por lo que la API detecta que la base ya está al día y no intenta recrearla.

### 2. Ejecutar la API

```powershell
cd RetoPedidos-Backend
dotnet run --project src/Pedidos.Api --launch-profile http
```

- API: `http://localhost:5080`
- Swagger: `http://localhost:5080/swagger`
- Health check: `http://localhost:5080/health`

Perfil HTTPS: `dotnet run --project src/Pedidos.Api --launch-profile https` (`https://localhost:7080`).

### Usuarios de prueba

| Email | Contraseña | Rol |
|---|---|---|
| `admin@pedidos.com` | `Admin123*` | Admin |
| `user@email.com` | `123456` | User |

## Configuración

`src/Pedidos.Api/appsettings.json`:

| Sección | Descripción |
|---|---|
| `ConnectionStrings:PedidosDb` | Por defecto `Server=.\SQLEXPRESS;Database=PedidosDB;Trusted_Connection=True;TrustServerCertificate=True`. Para la instancia por defecto usar `Server=localhost`; para LocalDB `Server=(localdb)\MSSQLLocalDB`. |
| `Jwt` | `Issuer`, `Audience`, `SecretKey` (mín. 32 caracteres), `ExpirationMinutes` (60 → `expiresIn: 3600`). |
| `Database:AutoMigrate` | `true` aplica migraciones pendientes al iniciar. |
| `Resilience` | Reintentos, umbrales del circuit breaker y timeout. |
| `RateLimiting` | Límites de `Login` (por IP) y `Api` (por usuario). |
| `Cors:AllowedOrigins` | Orígenes permitidos del frontend (`http://localhost:5173`). |
| `Serilog` | Niveles y sinks de logging. |

Toda la configuración puede sobrescribirse con variables de entorno, p. ej.:

```powershell
$env:ConnectionStrings__PedidosDb = "Server=localhost;Database=PedidosDB;User Id=sa;Password=***;TrustServerCertificate=True"
$env:Jwt__SecretKey = "<clave-segura-de-al-menos-32-caracteres>"
```

> ⚠️ La `SecretKey` incluida es solo para desarrollo. En producción debe provenir de variables de entorno, *user-secrets* o un gestor de secretos (Azure Key Vault, AWS Secrets Manager, etc.).

## Endpoints

### Autenticación

| Método | Ruta | Auth | Descripción |
|---|---|---|---|
| POST | `/auth/login` | Anónimo (rate limit) | Valida credenciales y devuelve el JWT |
| GET | `/auth/me` | Bearer | Datos del usuario autenticado |

Request / response de login (respeta el contrato del reto y agrega datos útiles para el cliente):

```json
// POST /auth/login
{ "email": "user@email.com", "password": "123456" }

// 200 OK
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiresIn": 3600,
  "tokenType": "Bearer",
  "expiresAt": "2025-01-10T15:00:00Z",
  "usuario": { "id": 2, "email": "user@email.com", "nombreCompleto": "Usuario Operador", "rol": "User" }
}
```

### Pedidos (requieren `Authorization: Bearer <token>`)

| Método | Ruta | Rol | Respuestas |
|---|---|---|---|
| GET | `/api/pedidos` | User/Admin | 200 (paginado), 400 |
| GET | `/api/pedidos/{id}` | User/Admin | 200, 404 |
| POST | `/api/pedidos` | User/Admin | 201 + `Location`, 400, 409 |
| PUT | `/api/pedidos/{id}` | User/Admin | 200, 400, 404, 409 |
| DELETE | `/api/pedidos/{id}` | User/Admin | 204, 404 (eliminación lógica) |
| GET | `/api/pedidos/resumen` | User/Admin | 200 (totales y distribución por estado) |
| GET | `/api/pedidos/siguiente-numero` | User/Admin | 200 (sugerencia `PED-###`) |
| GET | `/api/pedidos/eliminados` | **Admin** | 200, 403 |
| PATCH | `/api/pedidos/{id}/restaurar` | **Admin** | 200, 403, 404 |

`GET /api/pedidos` admite: `page`, `pageSize` (1–100), `search` (número o cliente, insensible a mayúsculas y tildes), `estado`, `fechaDesde`, `fechaHasta`, `sortBy` (`numeroPedido|cliente|fecha|total|estado`) y `sortDir` (`asc|desc`).

```json
// GET /api/pedidos?page=1&pageSize=10&sortBy=total&sortDir=desc
{
  "items": [
    { "id": 1, "numeroPedido": "PED-001", "cliente": "Juan Perez", "fecha": "2025-01-10",
      "total": 250.75, "estado": "Registrado", "fechaCreacion": "2025-01-01T00:00:00Z",
      "creadoPor": "seed", "fechaModificacion": null, "modificadoPor": null }
  ],
  "page": 1, "pageSize": 10, "totalCount": 8, "totalPages": 1,
  "hasPreviousPage": false, "hasNextPage": false
}
```

Estados válidos: `Registrado`, `EnProceso`, `Enviado`, `Entregado`, `Cancelado`.

La colección **Postman** (`postman/Pedidos.postman_collection.json`) incluye todos los casos, guarda el token automáticamente tras el login y trae ejemplos de errores de negocio.

## Seguridad

- **JWT Bearer** firmado con HMAC-SHA256; se validan emisor, audiencia, firma y expiración (`ClockSkew` de 30 s).
- **Claims**: `sub`, `email`, `name`, `role`, `jti`, `iat`, `nbf`, `exp`.
- **Autorización**: `[Authorize]` en todo el CRUD y política `AdminOnly` (rol `Admin`) para ver y restaurar eliminados.
- **401/403 consistentes** en formato ProblemDetails; si el token expiró se agrega la cabecera `X-Token-Expired: true`.
- **Contraseñas** con BCrypt (work factor 11). El login compara contra un hash ficticio cuando el usuario no existe para **evitar enumeración de usuarios por tiempo de respuesta**, y responde siempre "Credenciales inválidas".
- **Rate limiting**: login con ventana fija por IP (10/min) contra fuerza bruta; API con ventana deslizante por usuario (100/min). Responde `429` + `Retry-After`.
- **Cabeceras de seguridad** (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`), **CORS** restringido al frontend, HSTS y redirección HTTPS fuera de desarrollo.
- Las respuestas de error no exponen detalles internos (el stack trace solo se incluye en entorno Development).

## Resiliencia

Todas las operaciones de repositorio y `SaveChanges` se ejecutan dentro de un pipeline de **Polly v8** (`ResiliencePipelines.Database`):

1. **Retry**: 3 reintentos con backoff exponencial y *jitter*, solo ante errores **transitorios** (timeouts, deadlocks, red caída o conexión rechazada, throttling; ver `SqlTransientErrorDetector`). Errores de negocio o de datos (p. ej. clave duplicada) **no** se reintentan.
2. **Circuit Breaker**: si ≥ 50 % de las llamadas fallan (mín. 5 en 30 s) se abre por 15 s y responde de inmediato **503 + Retry-After** sin saturar la base de datos; luego pasa a semi-abierto para probar la recuperación.
3. **Timeout**: 10 s por operación.

Además: reintentos con backoff al aplicar migraciones al arrancar (útil con contenedores) y un health check `/health` que verifica la conexión con la base.

Comportamiento verificado con la base de datos apagada: la primera petición agota los reintentos y responde 503, y tras abrirse el circuito las siguientes responden 503 en ~10 ms.

## Reglas de negocio

| Regla | Dónde se garantiza |
|---|---|
| Total > 0 (y ≤ 99,999,999.99 con 2 decimales) | Validador (400) → invariante de dominio → `CHECK` en BD |
| Número de pedido único | Verificación previa (409) → índice `UNIQUE` en BD (respaldo ante concurrencia, también 409) |
| Solo usuarios autenticados acceden al CRUD | `[Authorize]` + JWT |
| Eliminación lógica | `Eliminado`, `FechaEliminacion`, `EliminadoPor` + *global query filter* de EF Core |
| Estado dentro del catálogo | Validador + `CHECK` en BD |
| Un pedido eliminado no se puede modificar | Invariante de dominio (422) |

El número de pedido se normaliza a mayúsculas y la unicidad considera también los pedidos eliminados (consistente con la restricción `UNIQUE` del modelo referencial). La auditoría (`CreadoPor`, `FechaCreacion`, `ModificadoPor`, `FechaModificacion`) se completa automáticamente con un `SaveChangesInterceptor`.

## Manejo de errores y logging

- **Manejo global** con `IExceptionHandler` → respuestas **RFC 7807 (ProblemDetails)** con `traceId`:

| Excepción | HTTP |
|---|---|
| `ValidationException` | 400 (con `errors` por campo) |
| `InvalidCredentialsException` | 401 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |
| `DomainException` | 422 |
| Error transitorio de BD / `BrokenCircuitException` | 503 + `Retry-After` |
| `TimeoutRejectedException` | 504 |
| Otras | 500 (sin detalles internos) |

- **Logging estructurado** con Serilog: consola legible y archivo JSON compacto con rotación diaria en `src/Pedidos.Api/logs/`. Se registran peticiones HTTP, inicios de sesión (exitosos y fallidos), operaciones CRUD con el usuario que las realiza y eventos de resiliencia (reintentos, apertura/cierre del circuito).

## Pruebas

```powershell
dotnet test
```

27 pruebas unitarias cubren las invariantes del dominio (`Pedido`), los casos de uso (`PedidoService`: total ≤ 0, duplicados, estados inválidos, not found, eliminación lógica, siguiente número, parámetros de consulta) y la autenticación (`AuthService`: credenciales válidas/ inválidas, usuario inexistente con hash ficticio, validación de entrada).

## Decisiones técnicas

- **Servicios de aplicación en lugar de MediatR**: para un dominio pequeño mantiene el código directo y fácil de seguir sin perder separación de responsabilidades.
- **Repositorio + Unit of Work** sobre EF Core: aísla la persistencia y permite aplicar la resiliencia en un solo lugar.
- **Polly en lugar de `EnableRetryOnFailure`**: permite combinar retry, circuit breaker y timeout con telemetría propia y una respuesta 503 explícita.
- **Paginación del lado del servidor**: `GET /api/pedidos` devuelve un objeto paginado para escalar a grandes volúmenes.
- **`DateOnly` en los DTOs**: la fecha del pedido viaja como `"2025-01-10"`, igual que el modelo del reto, mientras que en BD se mantiene `DATETIME`.
- **Collation `Modern_Spanish_CI_AI`**: búsquedas insensibles a mayúsculas y tildes ("gomez" encuentra "Gómez").

### Posibles mejoras

Refresh tokens con revocación, control de concurrencia optimista (`rowversion`), pruebas de integración con Testcontainers, versionado de API, caché distribuida para el resumen y despliegue con Docker / CI.
