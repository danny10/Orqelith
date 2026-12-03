#!/usr/bin/env bash
# Export Swagger through the real Development hosts on a disposable GitHub runner.
set -euo pipefail
[[ "${GITHUB_ACTIONS:-}" == true && -n "${RUNNER_TEMP:-}" ]] || { echo 'CI runner required.' >&2; exit 1; }
[[ $# == 2 ]] || { echo 'Usage: export-ci.sh <built repository> <new specification directory>' >&2; exit 1; }
root=$(realpath "$1")
output=$(realpath -m "$2")
temp=$(realpath "$RUNNER_TEMP")
[[ "$output" == "$temp/"* && ! -e "$output" && -f "$root/Orqelith.sln" ]] || { echo 'Invalid export destination or repository.' >&2; exit 1; }
mkdir -m 700 "$output"
private=$(mktemp -d "$temp/orq-openapi-private.XXXXXXXX")
mkdir -m 700 "$private/home" "$private/mfa"
key=$(openssl rand -hex 32)
connection='Server=tcp:127.0.0.1,1;Database=OrqelithOpenApiSchemaOnly;User ID=disabled;Password=SchemaOnlyNotARealCredential;Encrypt=True;TrustServerCertificate=True;Connect Timeout=1;ConnectRetryCount=0;Pooling=False'
pid=''
stop_host() {
  if [[ -n "$pid" ]]; then
    kill "$pid" 2>/dev/null || true
    wait "$pid" 2>/dev/null || true
    pid=''
  fi
}
trap stop_host EXIT
trap 'exit 130' INT TERM

export_service() {
  local service=$1 project=$2 port=$3 ready=0
  local binary="$root/$project/bin/Release/net10.0/$project.dll"
  [[ -f "$binary" ]] || { echo "Release assembly missing: $project" >&2; return 1; }
  # Refuse to fetch a schema from an unrelated local listener.
  python3 - "$port" <<'PY'
import socket, sys
with socket.socket() as sock:
    sock.bind(('127.0.0.1', int(sys.argv[1])))
PY
  (
    cd "$root/$project"
    exec env -i PATH="$PATH" HOME="$private/home" DOTNET_CLI_HOME="$private/home" \
      DOTNET_ROOT="${DOTNET_ROOT:-$(dirname "$(realpath "$(command -v dotnet)")")}" \
      ASPNETCORE_ENVIRONMENT=Development DOTNET_ENVIRONMENT=Development \
      ASPNETCORE_URLS="http://127.0.0.1:$port" \
      TRAMAVIREL_AUTH_DB_CONNECTION_STRING="$connection" TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING="$connection" TRAMAVIREL_COBROS_DB_CONNECTION_STRING="$connection" \
      ConnectionStrings__DefaultConnection="$connection" \
      Jwt__Issuer=OrqelithAuth Jwt__Audience=OrqelithApis Jwt__Key="$key" Jwt__SigningAlgorithm=HS256 \
      Auth__BaseUrl=http://127.0.0.1:19511/ Services__ClientesBaseUrl=http://127.0.0.1:19512/ \
      Security__MfaKeyDirectory="$private/mfa" Mail__SecurityFlowsEnabled=false Mail__Mode=Mailpit \
      Mail__Mailpit__Host=127.0.0.1 Mail__Mailpit__Port=1 \
      dotnet "$binary"
  ) > "$private/$service.log" 2>&1 &
  pid=$!
  for ((attempt=1; attempt<=60; attempt++)); do
    kill -0 "$pid" 2>/dev/null || { echo "$project exited before Swagger was available." >&2; return 1; }
    if curl --noproxy '*' --fail --silent --max-time 3 \
      "http://127.0.0.1:$port/swagger/v1/swagger.json" -o "$private/$service.json"; then
      kill -0 "$pid" 2>/dev/null || return 1
      python3 - "$private/$service.json" <<'PY'
import json, sys
with open(sys.argv[1], encoding='utf-8') as source:
    doc = json.load(source)
if not str(doc.get('openapi', '')).startswith(('3.0.', '3.1.')) or not isinstance(doc.get('paths'), dict) or not doc['paths']:
    raise SystemExit('Invalid or empty Swagger document')
PY
      cp "$private/$service.json" "$output/$service.json"
      ready=1
      break
    fi
    sleep 1
  done
  stop_host
  [[ "$ready" == 1 ]] || { echo "Swagger unavailable: $project" >&2; return 1; }
  echo "Exported $service specification from $project."
}
# No login, database migrations, readiness checks, bootstrap or business HTTP calls.
export_service auth OrqelithAuth 19511
export_service clientes OrqelithClientes 19512
export_service cobros OrqelithCobros 19513
