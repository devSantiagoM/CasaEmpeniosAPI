# ADR 0002 · Eventos entre módulos con patrón outbox

**Estado:** aceptada

## Contexto

Cuando se abre, renueva o rescata un contrato, la caja tiene que registrar el movimiento. Si Contratos guarda su cambio y *después* llama a Caja, un fallo entre los dos pasos deja un contrato rescatado sin su ingreso: es el problema de la **doble escritura**.

## Decisión

- El agregado registra eventos de integración (`ContratoRescatado`, etc.).
- `InsertOutboxMessagesInterceptor` los convierte en filas de `outbox_messages` dentro del mismo `SaveChanges` que el cambio de negocio.
- `OutboxProcessor<TContext>` (un `BackgroundService` por módulo que publica) lee los pendientes con `FOR UPDATE SKIP LOCKED` y los entrega en memoria a los `IIntegrationEventHandler<T>`.
- Los consumidores son **idempotentes**: guardan el id del mensaje en `processed_messages` (inbox) en la misma transacción que su efecto.

## Consecuencias

- ✅ Ningún evento se pierde y Contratos no conoce a Caja.
- ✅ Funciona con varias instancias de la API gracias a `SKIP LOCKED`.
- ⚠️ La entrega es **al menos una vez**: todo consumidor debe ser idempotente.
- ⚠️ **Consistencia eventual**: la caja se actualiza unos segundos después (configurable en `Outbox:Interval`).
- ⚠️ Los mensajes que agotan los reintentos quedan en la tabla con su error para revisión manual.

## Alternativas descartadas

- **Llamada directa o evento en memoria en el mismo request**: es simple, pero tiene el problema de la doble escritura.
- **Transacción distribuida o compartida entre `DbContext`**: acopla los módulos a nivel de base de datos.
- **Un broker (RabbitMQ, Kafka)**: no hace falta en un monolito. Si los módulos se separan, el processor puede publicar al broker sin cambiar a los productores.
