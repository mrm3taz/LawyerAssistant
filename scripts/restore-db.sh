#!/usr/bin/env bash
set -euo pipefail
if [[ $# -ne 1 || ! -f "$1" ]]; then echo "Usage: $0 backup-file.backup" >&2; exit 1; fi
printf 'WARNING: this will replace data in the current PostgreSQL database. Type RESTORE to continue: '
read -r answer
if [[ "$answer" != RESTORE ]]; then echo 'Cancelled.'; exit 1; fi
docker compose exec -T db sh -c 'exec pg_restore --clean --if-exists --no-owner -U "$POSTGRES_USER" -d "$POSTGRES_DB"' < "$1"
echo 'Database restored. Restore the matching App_Data/files backup as well.'
