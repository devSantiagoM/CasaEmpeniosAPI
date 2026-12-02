#!/usr/bin/env bash
# Genera una migración de EF Core para cada módulo (cada uno tiene su DbContext y su esquema).
#   ./scripts/migraciones.sh Inicial
set -euo pipefail

NOMBRE="${1:?Indica el nombre de la migración, por ejemplo: Inicial}"
STARTUP="src/CasaEmpenos.Api"

cd "$(dirname "$0")/.."
dotnet tool restore

# contexto | proyecto | carpeta de salida
MODULOS=(
  "AuthDbContext|src/CasaEmpenos.Api|Auth/Migrations"
  "ClientesDbContext|src/Modules/Clientes/CasaEmpenos.Modules.Clientes|Infrastructure/Migrations"
  "ContratosDbContext|src/Modules/Contratos/CasaEmpenos.Modules.Contratos|Infrastructure/Migrations"
  "CajaDbContext|src/Modules/Caja/CasaEmpenos.Modules.Caja|Infrastructure/Migrations"
  "VentasDbContext|src/Modules/Ventas/CasaEmpenos.Modules.Ventas|Infrastructure/Migrations"
)

for modulo in "${MODULOS[@]}"; do
  IFS='|' read -r contexto proyecto carpeta <<< "$modulo"
  echo "==> $contexto"
  ASPNETCORE_ENVIRONMENT=Development dotnet ef migrations add "$NOMBRE" \
    --project "$proyecto" \
    --startup-project "$STARTUP" \
    --context "$contexto" \
    --output-dir "$carpeta"
done
