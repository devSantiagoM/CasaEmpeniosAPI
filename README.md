# Casa de Empeños · API

Backend de un sistema de gestión para casas de empeño en Paraguay: clientes, tasación, contratos de empeño, renovaciones, rescates, caja y artículos en venta. Es un sistema **de uso interno**: todos los endpoints requieren sesión, salvo el login y el health check. Las reglas de la **Ley 2283/03** (y su modificación, la **Ley 2945/06**) y de la **Ley 2339/03** (tasas usurarias) están en el dominio y cubiertas por tests.

> Frontend: [casa-empenos-web](https://github.com/TU_USUARIO/casa-empenos-web) · Demo: _(link a la demo)_

## Stack

| | |
|---|---|
| Runtime | .NET 10 (LTS) · ASP.NET Core Minimal APIs |
| Datos | PostgreSQL 17 · EF Core 10 (un `DbContext` y un esquema por módulo) |
| Auth | ASP.NET Core Identity · cookie httpOnly · roles (Admin, Cajero, Tasador) |
| Validación | FluentValidation |
| Docs de la API | OpenAPI en `/openapi/v1.json`, solo en Development (el front genera sus tipos TypeScript desde acá) |
| Tests | xUnit · NetArchTest (límites de módulos) · WebApplicationFactory + PostgreSQL real |
| Entrega | Docker multi-stage · GitHub Actions |

## Arquitectura

**Monolito modular con vertical slices.** Cada módulo es dueño de sus datos y se organiza por casos de uso. Ese mismo corte por funcionalidades se usa en el front.

```mermaid
flowchart LR
    subgraph API["CasaEmpenos.Api (host)"]
        direction LR
        CL["Clientes<br/><small>esquema clientes</small>"]
        CO["Contratos<br/><small>esquema contratos</small>"]
        CA["Caja<br/><small>esquema caja</small>"]
        VE["Ventas<br/><small>esquema ventas</small>"]
    end
    CO -- "IClientesApi (consulta síncrona)" --> CL
    CO -- "eventos vía outbox<br/>ContratoCreado · Renovado · Rescatado" --> CA
    API --> PG[(PostgreSQL)]
```

```
src/
├── CasaEmpenos.Api/              host: Program.cs, auth, OpenAPI, middleware
├── CasaEmpenos.Shared/           kernel: Result, eventos, outbox/inbox, helpers HTTP
└── Modules/
    ├── Clientes/
    │   ├── CasaEmpenos.Modules.Clientes.Contracts/   ← lo único que ven otros módulos
    │   └── CasaEmpenos.Modules.Clientes/
    │       ├── Domain/            Cliente
    │       ├── Features/          RegistrarCliente, BuscarClientes, ObtenerCliente
    │       └── Infrastructure/    ClientesDbContext, ClientesApi
    ├── Contratos/                 el núcleo: intereses, estados, reglas legales
    ├── Caja/                      reacciona a los eventos de Contratos
    └── Ventas/                    artículos en venta
tests/
├── CasaEmpenos.Modules.Contratos.Tests/   reglas de negocio, sin base de datos
├── CasaEmpenos.ArchitectureTests/         un módulo no puede tocar los internos de otro
└── CasaEmpenos.Api.IntegrationTests/      flujo completo contra PostgreSQL
```

Reglas que se cumplen (y que verifican los tests de arquitectura):

- **Cada módulo es dueño de sus datos**: tiene su propio esquema y ningún módulo lee las tablas de otro.
- **Los módulos se comunican por contratos públicos** (`*.Contracts`): una interfaz de consulta o eventos de integración.
- **Un slice por caso de uso**: request, validación, handler y endpoint en un solo archivo.
- **Las reglas legales viven en el dominio**, no en los handlers, así se prueban con tests unitarios puros.

Más detalle en [docs/arquitectura.md](docs/arquitectura.md) y en las decisiones de [docs/adr](docs/adr).

### Eventos con patrón outbox

Al rescatar una prenda cambian dos módulos: el contrato pasa a *Rescatado* y la caja registra el ingreso. Para que nunca quede una cosa sin la otra:

1. `Contrato.Rescatar()` cambia el estado y registra el evento `ContratoRescatado`.
2. Al guardar, un interceptor de EF Core escribe el evento en `contratos.outbox_messages` **en la misma transacción**.
3. `OutboxProcessor` lee los mensajes pendientes (`FOR UPDATE SKIP LOCKED`) y se los entrega a los handlers suscritos.
4. Caja registra el movimiento y anota el id en `caja.processed_messages` (**inbox**) en el mismo commit. Si el evento llega dos veces, la segunda se descarta.

El test `FlujoRescateTests` lo prueba de punta a punta. Ver [ADR 0002](docs/adr/0002-outbox.md).

## Reglas legales implementadas

| Norma | Regla | Dónde |
|---|---|---|
| Ley 2945/06 (art. 2 inc. c) | Solo bienes muebles **no registrables** | `CategoriaPrenda` |
| Ley 2283/03, art. 4 | Intereses por períodos de al menos 30 días | `ReglasLegales.DiasPorPeriodo` |
| Ley 2283/03, art. 4 | Conservación ≤ 50% de la tasa de interés | `SolicitudContrato.Validar` |
| Ley 2283/03, art. 4 + Ley 489/95 art. 44 | Tasa ≤ tope que publica el BCP cada mes | `TopesTasa`, `appsettings.json` |
| Ley 2339/03 | Moratorio = tasa pactada; punitorio ≤ 30% del moratorio | `Contrato.Liquidar` |
| Ley 2283/03, art. 5 y 8 a | Datos del cliente y número correlativo en el comprobante | `Contrato`, tabla `numeradores` |
| Ley 2283/03, art. 8 c | Cancelación anticipada en cualquier momento | `Contrato.Rescatar` |
| Ley 2283/03, art. 9 | Remate pasados 60 días; sin rescate después del aviso | `EstadoContrato`, `RegistrarAvisoRemate` |

Lista completa, supuestos y pendientes en [docs/reglas-legales.md](docs/reglas-legales.md). *Es un proyecto de portafolio: esto no es asesoramiento legal.*

## Cómo correrlo

El repo no contiene contraseñas, ni siquiera las de desarrollo. Se definen una sola vez en tu máquina:

**1. Variables para Docker Compose.** Copia `.env.example` a `.env` (está en `.gitignore`) y completa los dos valores:

```bash
cp .env.example .env       # en PowerShell: Copy-Item .env.example .env
```

**2a. Con Docker (todo incluido):**

```bash
docker compose up --build
# API:     http://localhost:8080
# OpenAPI: http://localhost:8080/openapi/v1.json (solo en Development)
```

**2b. Con `dotnet run` (base en Docker).** La API lee los secretos de [User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), que se guardan en tu perfil de usuario y no en el proyecto. Usa las mismas contraseñas que pusiste en `.env`:

```bash
docker compose up db -d
dotnet user-secrets set "ConnectionStrings:Database" "Host=localhost;Port=5432;Database=casa_empenos;Username=postgres;Password=<POSTGRES_PASSWORD>;Include Error Detail=true" --project src/CasaEmpenos.Api
dotnet user-secrets set "Seed:PasswordDemo" "<SEED_PASSWORD_DEMO>" --project src/CasaEmpenos.Api
dotnet run --project src/CasaEmpenos.Api
```

En Development se crean usuarios de demo con la contraseña `SEED_PASSWORD_DEMO`:

| Usuario | Rol | Puede |
|---|---|---|
| `admin@demo.py` | Admin | todo |
| `tasador@demo.py` | Tasador | registrar clientes y abrir contratos |
| `cajero@demo.py` | Cajero | renovar, rescatar y ver la caja |

`src/CasaEmpenos.Api/CasaEmpenos.Api.http` tiene requests de ejemplo para todo el flujo (completa `@passwordDemo` solo en tu copia local).

### Migraciones

Cada módulo tiene sus propias migraciones. Para generarlas (por ejemplo, la inicial):

```bash
./scripts/migraciones.sh Inicial
```

Mientras un módulo no tenga migraciones, la API crea sus tablas desde el modelo al arrancar. Así el primer `docker compose up` funciona igual.

## Tests

Los de integración usan PostgreSQL real. La base de pruebas (`casa_empenos_tests`) se borra y se recrea en cada corrida, y la contraseña de los usuarios de prueba se genera al azar.

```powershell
docker compose up db -d
$env:TEST_DATABASE = "Host=localhost;Port=5432;Database=casa_empenos_tests;Username=postgres;Password=<POSTGRES_PASSWORD>"
dotnet test
```

En bash: `export TEST_DATABASE="..."`. En CI, el workflow levanta un PostgreSQL efímero y define la variable solo.

## Seguridad

Es un sistema de uso interno: se asume que nadie entra sin una cuenta creada por la casa.

- **Denegar por defecto**: la política de autorización por defecto exige sesión. Solo `POST /api/auth/login` y `GET /health` son anónimos; un endpoint nuevo queda protegido aunque se olvide `RequireAuthorization`.
- **Roles por operación**: Tasador abre contratos, Cajero cobra y ve la caja, Admin publica avisos de remate y artículos.
- **Sesión**: cookie httpOnly, `Secure` y `SameSite=Lax`, con expiración deslizante de 8 h. Las claves de Data Protection se guardan en la base.
- **Fuerza bruta**: bloqueo de la cuenta tras 5 intentos fallidos (Identity) y un máximo de 10 intentos de login por minuto por IP.
- **Superficie mínima**: el documento OpenAPI solo se publica en Development y no hay registro público de usuarios.
- **Concurrencia**: un rescate cobrado dos veces a la vez falla con 409 (`xmin`).
- **Sin secretos en el repo**: las contraseñas viven en `.env` (Docker) y User Secrets (`dotnet run`); en producción, en las variables de entorno de la plataforma. PostgreSQL y la API escuchan solo en `127.0.0.1`.

Para restringir también el acceso por red (no solo por login), conviene poner el front detrás de la protección de Vercel (contraseña o lista de IPs) o de una VPN, y que la API acepte tráfico solo desde ahí.

> Los usuarios de demo (`Seed:DatosDemo`) son para el portafolio. En una instalación real, el seed va apagado y los usuarios los crea un administrador.

## Variables de entorno (producción)

| Variable | Ejemplo |
|---|---|
| `ConnectionStrings__Database` | `Host=...;Database=...;Username=...;Password=...;SSL Mode=Require` |
| `Seed__DatosDemo` / `Seed__PasswordDemo` | `true` / *(una contraseña propia)* para la demo pública |
| `Contratos__TopesTasaUsuraria__0__Desde` … | tope mensual del BCP (o editar `appsettings.json`) |

El front en Vercel llama a esta API a través de *rewrites* (`/api/*`), así que la cookie de sesión queda en el dominio del front y no hace falta configurar CORS.

## Roadmap

- [ ] Remate y adjudicación → evento `ContratoAdjudicado` → Ventas publica la prenda.
- [ ] Abono parcial a capital y ampliación del préstamo.
- [ ] Apertura, cierre y arqueo de caja por turno.
- [ ] Libro de bienes no redimidos y extracto para la municipalidad (Ley 2945/06).
- [ ] Facturación electrónica (SIFEN, ambiente de pruebas).
- [ ] Topes de tasa administrables desde el sistema (hoy están en configuración).
