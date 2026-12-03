#!/usr/bin/env bash
set -euo pipefail
[[ "${GITHUB_ACTIONS:-}" == true && -n "${RUNNER_TEMP:-}" && -n "${GITHUB_WORKSPACE:-}" ]] || { echo 'CI runner required.' >&2; exit 1; }
root=$(realpath "$GITHUB_WORKSPACE")
cd "$root"
exporter="$root/frontend/tools/openapi/export-ci.sh"
# The result directory is dedicated to sanitized specifications and review artifacts.
evidence="$RUNNER_TEMP/orq-openapi-evidence"
mkdir -m 700 "$evidence"
node --test frontend/tools/openapi/route-contracts.test.mjs

dotnet build Orqelith.sln -c Release
bash "$exporter" "$root" "$evidence/current"
# The checked-in reference is optional for the initial comparison. If any reference
# file exists, require all three. Never silently replace a partial reference.
baseline="$root/frontend/tools/openapi/baseline"
if [[ -e "$baseline" ]]; then
  for service in auth clientes cobros; do
    [[ -f "$baseline/$service.json" && ! -L "$baseline/$service.json" ]] || { echo 'Incomplete approved OpenAPI baseline.' >&2; exit 1; }
  done
  echo 'Comparing with the checked-in, reviewable OpenAPI baseline.'
else
  reference="${ORQ_OPENAPI_BASE_SHA:-}"
  if [[ -z "$reference" || "$reference" =~ ^0+$ ]]; then
    reference=$(git rev-parse HEAD^)
  fi
  [[ "$reference" =~ ^[0-9a-fA-F]{40}$ ]] || { echo 'Invalid baseline commit.' >&2; exit 1; }
  git cat-file -e "$reference^{commit}"
  previous=$(mktemp -d "$RUNNER_TEMP/orq-openapi-base.XXXXXXXX")
  git worktree add --detach "$previous" "$reference"
  echo "Comparing with previous source commit $reference."
  (cd "$previous" && dotnet build Orqelith.sln -c Release)
  bash "$exporter" "$previous" "$evidence/baseline"
  baseline="$evidence/baseline"
fi
# The review command fails on missing frontend routes or schema drift. On an
# intentional change, inspect the current JSON and approve all three snapshots.
(cd "$root/frontend" && npm run openapi:review -- "$evidence/current" "$evidence/review" "$baseline")
