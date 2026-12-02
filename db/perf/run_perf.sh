#!/usr/bin/env bash
# Перевірка індексів на окремій базі library_perf
set -euo pipefail
cd "$(dirname "$0")"

psql_perf() {
    docker exec library_db psql -U postgres -d library_perf -X -q -v ON_ERROR_STOP=1 "$@"
}

docker exec library_db psql -U postgres -X -q \
    -c 'SET client_min_messages = warning' \
    -c 'DROP DATABASE IF EXISTS library_perf' \
    -c 'CREATE DATABASE library_perf'

psql_perf -f /docker-entrypoint-initdb.d/01_schema.sql \
          -f /docker-entrypoint-initdb.d/02_logic.sql \
          -f /docker-entrypoint-initdb.d/perf/perf_data.sql

psql_perf -f /docker-entrypoint-initdb.d/perf/perf_queries.sql > /dev/null
psql_perf -f /docker-entrypoint-initdb.d/perf/perf_queries.sql > perf_before.txt

psql_perf -f /docker-entrypoint-initdb.d/03_indexes.sql -c 'VACUUM ANALYZE'

psql_perf -f /docker-entrypoint-initdb.d/perf/perf_queries.sql > /dev/null
psql_perf -f /docker-entrypoint-initdb.d/perf/perf_queries.sql > perf_after.txt

psql_perf -c "
    SELECT indexrelname AS index_name, relname AS table_name,
           pg_size_pretty(pg_relation_size(indexrelid)) AS size, idx_scan
    FROM pg_stat_user_indexes
    WHERE indexrelname LIKE 'idx_%' OR indexrelname = 'lon_active_unq'
    ORDER BY relname, indexrelname" > perf_indexes.txt

grep 'Execution Time' perf_before.txt perf_after.txt
