# Reglas legales

Resumen de la normativa paraguaya aplicada al sistema y de cómo se refleja en el código.
**Es un proyecto de portafolio, no asesoramiento legal.** Las reglas exactas deben verificarse en el texto oficial (BACN).

## Ley 2283/03 (casas de empeño) y Ley 2945/06 (modificación)

| Artículo | Qué exige | Implementación | Estado |
|---|---|---|---|
| 2 inc. c (mod. 2945/06) | El empeño es sobre bienes muebles **no registrables** | `CategoriaPrenda` no tiene vehículos ni otros registrables | ✅ |
| 4 | Intereses y cargos por períodos de al menos 30 días | `ReglasLegales.DiasPorPeriodo`; el plazo debe ser múltiplo de 30 | ✅ |
| 4 | Tasa máxima = art. 44 de la Ley 489/95 (tope del BCP) | `TopesTasa` + configuración mensual | ✅ |
| 4 | Conservación ≤ 50% de la tasa de interés | `SolicitudContrato.Validar` | ✅ |
| 4 | Interés, tasación y conservación deben figurar en el comprobante | `ContratoDto` + comprobante imprimible del front | ✅ |
| 5 | Registro de cada operación: prenda, fecha y hora, vencimiento, cliente, cédula y fecha de expedición, monto, número | Datos del `Contrato` + `Cliente` | ✅ (falta el reporte del libro) |
| 8 a | Contrato/comprobante con todos los datos, título "Comprobante de Empeño", numeración correlativa, RUC de la casa | Tabla `numeradores`; comprobante en el front | ✅ |
| 8 b | Recibo con el nuevo vencimiento en cada renovación | `RenovarContrato` devuelve el nuevo vencimiento | ✅ (falta el PDF) |
| 8 c | Cancelación anticipada en cualquier momento, con intereses hasta el vencimiento original | `Contrato.Rescatar` cobra el período completo | ✅ |
| 8 d | Al cancelar: marcar el comprobante, devolver la prenda, conservarlo 5 años | Estado `Rescatado` + `FechaCierre` | 🟡 falta la política de retención |
| 8 e | Copia de la cédula | — | ⏳ adjuntos pendientes |
| 8 f (mod. 2945/06) | Libro de bienes no redimidos: destino, comprador y su documento, monto, rematador | — | ⏳ con el módulo de remates |
| 8 g | Seguro de cada prenda | — | ⏳ |
| 9 | Remate solo pasados 60 días del vencimiento; aviso en un diario 3 veces durante al menos 5 días; antes del aviso el cliente puede recuperar la prenda | Estados `HabilitadoParaRemate` y `AvisoRematePublicado` | ✅ |
| 10 | Pérdida del comprobante: acta con verificación de identidad | — | ⏳ |
| 2945/06 art. 2 | Extracto de bienes no redimidos a la municipalidad, en 10 días | — | ⏳ |

## Ley 2339/03 (tasas usurarias)

- El interés moratorio no puede superar la tasa pactada: se usa la misma tasa.
- El punitorio no puede superar el 30% del moratorio y se calcula sobre el saldo vencido: `FactorPunitorio ≤ 0,30`.
- El BCP publica cada mes el tope efectivo anual. Para noviembre de 2026: **27,07% en guaraníes y 11% en moneda extranjera**. Se configura en `Contratos:TopesTasaUsuraria` y se aplica el último vigente.

## Ley 7593/2025 (datos personales)

Promulgada el 27/11/2025, con dos años de transición. El sistema registra la aceptación de la política de privacidad del cliente, restringe el acceso por rol y deja auditado quién registró cada dato. La base legal exacta de cada tratamiento debe validarse.

## Supuestos de diseño

1. **Comparación con el tope**: la tasa mensual se convierte a efectiva anual con `(1 + i)^12 − 1`. La conservación tiene su propio límite (art. 4) y no se suma a la tasa.
2. **Mora por fracción**: cada fracción de 30 días de atraso cuenta como un período completo.
3. **Renovación con atraso**: el nuevo período empieza al final de los períodos de mora pagados, así los períodos cobrados quedan contiguos.
4. **Aviso de remate**: por prudencia, se exige que hayan pasado los 60 días antes de registrar el aviso (la ley pone ese plazo para el remate en sí).
5. **Gasto de tasación**: se cobra una sola vez, en la primera renovación o en el rescate.
