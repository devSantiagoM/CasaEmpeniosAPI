# ADR 0001 · Monolito modular con vertical slices

**Estado:** aceptada

## Contexto

Es un sistema con dominios claros (clientes, contratos, caja, ventas) que desarrolla y despliega una sola persona. Hay reglas de negocio densas (intereses, plazos legales) que conviene aislar y probar.

## Decisión

- Un solo despliegue, dividido en **módulos** con su propio esquema de base de datos y un proyecto `*.Contracts` como única API pública.
- Dentro de cada módulo, **vertical slices**: un archivo por caso de uso.
- Las reglas viven en el **dominio** (`Contrato`, `SolicitudContrato`), no en los handlers.
- Los límites se verifican con **tests de arquitectura** (NetArchTest).

## Alternativas descartadas

- **Microservicios**: para una sola persona suman complejidad de sistema distribuido (red, despliegues, consistencia) sin beneficio. Si algún día hiciera falta, un módulo con su esquema y sus eventos ya está listo para extraerse.
- **Clean Architecture por capas** (Api/Application/Domain/Infrastructure): es válida, pero cada funcionalidad queda repartida en cuatro proyectos y la estructura ya no coincide con la del front, que se organiza por funcionalidades.

## Consecuencias

- Cambiar algo de "renovar contrato" toca un archivo de `Features/` y, si cambia la regla, el dominio.
- Hay que respetar los contratos entre módulos: un módulo no puede hacer un `JOIN` contra las tablas de otro.
