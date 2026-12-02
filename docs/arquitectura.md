# Arquitectura

## Monolito modular

Un solo proceso y una sola base de datos, divididos en módulos con límites explícitos:

| Módulo | Responsabilidad | Esquema | Publica | Consume |
|---|---|---|---|---|
| Clientes | Alta y búsqueda de clientes | `clientes` | `IClientesApi` | — |
| Contratos | Tasación, contratos, intereses, estados | `contratos` | `ContratoCreado`, `ContratoRenovado`, `ContratoRescatado` | `IClientesApi` |
| Caja | Movimientos y saldos | `caja` | — | eventos de Contratos |
| Ventas | Artículos en venta (mostrador) | `ventas` | — | *(próximo: `ContratoAdjudicado`)* |
| Identidad (host) | Usuarios, roles, claves de Data Protection | `identidad` | — | — |

Cada módulo tiene dos proyectos:

- `CasaEmpenos.Modules.X.Contracts`: interfaces y eventos públicos. Es lo único que otro módulo puede referenciar.
- `CasaEmpenos.Modules.X`: `Domain/`, `Features/` e `Infrastructure/`. El `DbContext` es `internal`.

`CasaEmpenos.ArchitectureTests` hace fallar el build si se rompe un límite.

## Vertical slices

Cada caso de uso es un archivo en `Features/` con su request, su validador (FluentValidation), su handler y el mapeo del endpoint. No hay capas genéricas de "servicios" ni "repositorios": el handler usa el `DbContext` del módulo directamente y delega las reglas en el dominio.

```
Features/OperacionesContrato.cs
└── RescatarContrato
    ├── Map(...)       POST /api/v1/contratos/{id}/rescate · política OperarCaja
    └── Handle(...)    carga el contrato → contrato.Rescatar(hoy) → SaveChanges
```

## Comunicación entre módulos

- **Consulta síncrona**: cuando un módulo necesita un dato de otro *en el momento*. Por ejemplo, Contratos lee el cliente con `IClientesApi` para copiarlo en el comprobante.
- **Eventos asíncronos vía outbox**: cuando un módulo tiene que *reaccionar* a algo que pasó en otro. Por ejemplo, Caja registra movimientos cuando Contratos abre, renueva o rescata.

### Outbox / inbox

```mermaid
sequenceDiagram
    autonumber
    participant H as RescatarContrato (handler)
    participant C as Contrato (dominio)
    participant DB as PostgreSQL
    participant P as OutboxProcessor
    participant K as Caja (handler)

    H->>C: Rescatar(hoy)
    C-->>H: Liquidacion + evento ContratoRescatado
    H->>DB: SaveChanges: UPDATE contratos + INSERT outbox_messages (1 transacción)
    loop cada 2 s
        P->>DB: SELECT ... FOR UPDATE SKIP LOCKED
        P->>K: Handle(ContratoRescatado)
        K->>DB: ¿ya está en processed_messages?
        K->>DB: INSERT movimientos + INSERT processed_messages (1 transacción)
        P->>DB: UPDATE outbox_messages SET processed_on_utc
    end
```

Garantías y costos:

- **Al menos una vez**: si la app se cae entre los pasos 6 y 7, el mensaje se entrega de nuevo. `processed_messages` lo descarta.
- **Reintentos**: si un handler falla, el mensaje queda pendiente con su error y se reintenta hasta `Outbox:MaxAttempts`.
- **Consistencia eventual**: la caja se actualiza unos segundos después del rescate.

## Fechas

Los vencimientos se cuentan en días de Paraguay (`America/Asuncion`), no en UTC: `ICalendario.Hoy()`. Un job (`VencimientosJob`) marca los contratos vencidos y los habilitados para remate, y cada lectura calcula además el estado al día (`Contrato.EstadoAl`).

## Concurrencia

`Contrato.Version` se mapea a la columna de sistema `xmin` de PostgreSQL. Si dos cajeros rescatan el mismo contrato al mismo tiempo, el segundo recibe `409 Conflict`.

## Numeración de comprobantes

El número del "Comprobante de Empeño" sale de una fila contador (`contratos.numeradores`) que se actualiza dentro de la misma transacción que el contrato. No se usa una secuencia porque una secuencia no se revierte si la transacción falla, y la numeración debe ser correlativa.
