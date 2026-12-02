#!/usr/bin/env bash
# restore.sh — відновлення бази з резервної копії та звірка контрольних сум
set -euo pipefail

dir=$(realpath -e "${1:?"Використання: ./restore.sh <тека копії> [база, типово library_restore]"}")
db=${2:-library_restore}
cd "$(dirname "$0")"

psql() { docker exec -i -e PGOPTIONS="-c client_min_messages=warning" library_db psql -U postgres -v ON_ERROR_STOP=1 -q "$@"; }
pg_restore() { docker exec -i library_db pg_restore -U postgres "$@" < "$dir/library.dump"; }

pg_restore --list > /dev/null
psql -d postgres -c "DROP DATABASE IF EXISTS $db WITH (FORCE)"
if [ "$db" = library ]; then
    pg_restore -d postgres --create --exit-on-error
else
    psql -d postgres -c "CREATE DATABASE $db"
    pg_restore -d "$db" --single-transaction
fi

diff "$dir/checksums.txt" <(psql -d "$db" -At < checksums.sql)
echo "Базу $db відновлено, контрольні суми збігаються"
