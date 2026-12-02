# Бібліотека: база даних та інформаційна система

Курсова робота з дисципліни «Технології проєктування та адміністрування баз даних та сховищ даних».
Виконав Бабарика О. М., група ІПЗ-33, ДУІКТ, 2026.

Реляційна база даних бібліотеки в PostgreSQL 17 з бізнес-логікою на рівні СКБД, REST API на ASP.NET Core
та вебінтерфейс бібліотекаря. Система розгортається в Docker Compose.

![Каталог книг у вебінтерфейсі](screenshots/ui_catalog.png)

## Можливості
- каталог жанрів, авторів і книг, пошук за назвою, автором і жанром
- облік читачів і бібліотекарів
- видача та повернення книг з перевіркою правил: ліміт 5 книг, блокування читача, наявність примірника
- штраф 5 грн за кожен день прострочення та облік його оплати
- звіти: популярні книги та жанри, боржники, навантаження бібліотекарів
- ролі доступу, індекси, резервне копіювання з перевіркою контрольних сум

## Технології
PostgreSQL 17 (PL/pgSQL, pg_trgm), C# і .NET 10, ASP.NET Core Web API, Entity Framework Core 10 + Npgsql,
Swagger UI, HTML, CSS, JavaScript, Docker Compose.

![Схема бази даних](screenshots/er_diagram1.png)

## Структура
```
db/
  01_schema.sql        таблиці, ключі, обмеження (розд. 4.2.1)
  02_logic.sql         функції, представлення, тригери, процедури
  03_indexes.sql       індекси
  04_roles.sql         ролі та права
  05_seed.sql          тестові дані
  library.dbml         ER-модель для dbdiagram.io
  demo/06_queries.sql  інформаційно-пошукові запити (розд. 4.3.3)
  demo/07_procedures_demo.sql  демо видачі/повернення/помилок (з ROLLBACK)
  perf/perf_data.sql   генерація ~1 млн видач у базі library_perf
  perf/perf_queries.sql  5 запитів з EXPLAIN ANALYZE
  perf/run_perf.sh     запуск тесту → perf_before.txt, perf_after.txt, perf_indexes.txt
app/
  Models/, Data/LibraryContext.cs   згенеровано dotnet ef dbcontext scaffold
  Data/LibraryContext.Functions.cs  функції БД для LINQ, keyless-модель пошуку
  Dtos.cs              DTO запитів і відповідей
  Controllers/         genres, authors, books, readers, librarians, loans, reports
  Infrastructure/      перетворення помилок PostgreSQL у відповіді 400/403/409
  wwwroot/             вебінтерфейс: каталог, читачі, видачі, звіти (HTML, CSS, JavaScript)
  Dockerfile           багатоетапна збірка образу API
backup/
  backup.sh            дамп бази (-Fc), ролі, контрольні суми таблиць → backup/<дата_час>/
  restore.sh           відновлення з копії та звірка контрольних сум
  checksums.sql        кількість рядків і md5 кожної таблиці
docs/diagrams/         схеми PlantUML: контекстна модель, ER-модель, алгоритм видачі, архітектура
screenshots/           схема бази даних (dbdiagram.io) і знімки вебінтерфейсу
```

## Запуск
```sh
docker compose up -d --build  # БД + API; перший запуск виконує db/*.sql за алфавітом
docker compose up -d db       # лише БД
docker compose down -v        # повністю видалити БД (том) — наступний up створить її заново
```
Вебінтерфейс: http://localhost:5080 · Swagger: http://localhost:5080/swagger

Підключення (DataGrip / psql): `localhost:5440`, база `library`.

| Користувач | Пароль | Роль |
|---|---|---|
| postgres | postgres | власник (суперкористувач) |
| admin_user | admin_pass | library_admin |
| librarian_user | librarian_pass | library_staff |
| guest_user | guest_pass | library_guest |
| library_app | app_pass | обліковий запис API |

Паролі навчальні й призначені лише для локального запуску.

## API без Docker
```sh
docker compose stop api       # звільнити порт 5080
cd app && dotnet run
```
Перегенерувати моделі після зміни схеми (файл `Data/LibraryContext.Functions.cs` не перезаписується):
```sh
dotnet ef dbcontext scaffold "Host=localhost;Port=5440;Database=library;Username=postgres;Password=postgres" \
    Npgsql.EntityFrameworkCore.PostgreSQL -o Models --context-dir Data -c LibraryContext --no-onconfiguring --force
```

## Резервне копіювання
```sh
./backup/backup.sh                              # нова копія в backup/<дата_час>/
./backup/restore.sh backup/<дата_час>           # відновити в окрему базу library_restore
./backup/restore.sh backup/<дата_час> library   # відновити основну базу
```
Ролі зберігаються на рівні кластера, тому `pg_dump` їх не містить. На новому сервері спочатку виконати `roles.sql` з копії.

## Демо-скрипти
```sh
docker exec -it library_db psql -U postgres -d library -f /docker-entrypoint-initdb.d/demo/06_queries.sql
docker exec -it library_db psql -U postgres -d library -f /docker-entrypoint-initdb.d/demo/07_procedures_demo.sql
./db/perf/run_perf.sh
```
