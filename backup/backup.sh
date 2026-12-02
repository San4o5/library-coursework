#!/usr/bin/env bash
# backup.sh — резервна копія бази library: дамп, ролі та контрольні суми таблиць
set -euo pipefail
cd "$(dirname "$0")"

dir=$(date +%Y-%m-%d_%H-%M-%S)
mkdir "$dir"

docker exec library_db pg_dump -U postgres -d library -Fc > "$dir/library.dump"
docker exec library_db pg_dumpall -U postgres --roles-only > "$dir/roles.sql"
docker exec -i library_db psql -U postgres -d library -At < checksums.sql > "$dir/checksums.txt"

ls -lh "$dir"
