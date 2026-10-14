#!/usr/bin/env bash
set -euo pipefail
# Run from the repository root. Docker Compose's named pgdata volume remains intact.
output="${1:-lawyerassistant-$(date +%Y%m%d-%H%M%S).backup}"
if [[ -e "$output" ]]; then echo "Refusing to overwrite $output" >&2; exit 1; fi
docker compose exec -T db sh -c 'exec pg_dump -Fc -U "$POSTGRES_USER" "$POSTGRES_DB"' > "$output"
echo "Backup written to $output. Back up the API's App_Data/files directory separately."
