# TaskFlow

TaskFlow - веб-приложение для управления личными задачами: проекты, теги, приоритеты, статусы
(`Todo -> InProgress -> Done`), сроки, поиск и фильтры. Каждый пользователь видит только свои задачи.

Автор: Mihailov Piotr. Репозиторий: https://github.com/mihailovp04-projects/TaskFlow

## Технологии

- .NET 10, C# 14
- ASP.NET Core 10 Web API (контроллеры), OpenAPI + Scalar
- ASP.NET Core Identity (API endpoints, Bearer-токены)
- Entity Framework Core 10 + SQL Server 2022
- Blazor WebAssembly (standalone), nginx
- Docker, Docker Compose
- xUnit, NSubstitute, bUnit, WebApplicationFactory, SQLite in-memory, coverlet + ReportGenerator

## Скриншоты

Дашборд после входа: карточки по статусам и приоритетам, просроченные задачи.

![Дашборд](submissions/week-10/dashboard.png)

Список задач с фильтрами в адресной строке.

![Список задач](submissions/week-08/filters-url.png)

Ошибки валидации в форме задачи.

![Валидация формы](submissions/week-06/task-form-validation.png)

Три сервиса в `docker compose ps` после запуска из чистого клона.

![docker compose ps](submissions/week-09/clean-clone-ps.png)

## Быстрый старт в Docker

Требования: Docker Desktop.

```powershell
git clone https://github.com/mihailovp04-projects/TaskFlow.git
cd TaskFlow
Copy-Item .env.example .env      # задайте MSSQL_SA_PASSWORD в .env
docker compose up -d --build
docker compose ps
```

- Веб-интерфейс: http://localhost:5090
- API: http://localhost:5080, документация: http://localhost:5080/scalar/v1
- Проверка состояния: http://localhost:5080/health

Остановка: `docker compose down` (данные остаются в томе `sqldata`), полная очистка: `docker compose down -v`.

## Локальный запуск без Docker

Требования: .NET SDK 10.0.x, SQL Server 2022 (локально), `dotnet-ef`.

```powershell
dotnet tool install --global dotnet-ef --version 10.*
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=TaskFlowDb;Trusted_Connection=True;TrustServerCertificate=True" --project src/TaskFlow.Api
dotnet ef database update --project src/TaskFlow.Infrastructure --startup-project src/TaskFlow.Api
dotnet run --project src/TaskFlow.Api --launch-profile http
```

Во втором терминале:

```powershell
dotnet run --project src/TaskFlow.Web
```

Откройте http://localhost:5090.

## Конфигурация и секреты

| Где | Что | Как задать |
|---|---|---|
| Docker | `MSSQL_SA_PASSWORD`, `SQL_HOST_PORT` | файл `.env` (копия `.env.example`, в Git не попадает) |
| Локально | `ConnectionStrings:DefaultConnection` | `dotnet user-secrets` в проекте `src/TaskFlow.Api` |
| API | `Cors:AllowedOrigins` | `appsettings.json` / переменная `Cors__AllowedOrigins__0` |
| Web | адрес API | `wwwroot/appsettings.json`, в Docker `appsettings.Docker.json` |

Пароли и строки подключения с паролем в репозиторий не коммитятся.

## Тесты и покрытие

```powershell
dotnet test TaskFlow.slnx
dotnet tool install --global dotnet-reportgenerator-globaltool
Get-ChildItem tests -Directory -Recurse -Filter TestResults | Remove-Item -Recurse -Force
dotnet test TaskFlow.slnx --collect:"XPlat Code Coverage"
reportgenerator -reports:"tests/**/TestResults/**/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:"Html;TextSummary" -assemblyfilters:"+TaskFlow.Domain;+TaskFlow.Api"
Get-Content coverage-report/Summary.txt -TotalCount 15
```

Результат на v1.0: 179 тестов, покрытие строк TaskFlow.Domain + TaskFlow.Api 91.5%, ветвей 75%.
Отчёт открывается в `coverage-report/index.html` (папка в `.gitignore`).

| Проект | Вид тестов | Что проверяет |
|---|---|---|
| `tests/TaskFlow.Domain.Tests` | unit (xUnit + NSubstitute) | правила и переходы `TaskItem`, `TaskService`, `TaskTagService`, отчёты, экспорт, уведомления |
| `tests/TaskFlow.Api.Tests` | интеграционные (WebApplicationFactory + SQLite) | HTTP-контракт, валидация, 401/404/409, владение задачами и проектами, дашборд, пагинация, сортировка, теги |
| `tests/TaskFlow.Web.Tests` | компонентные (bUnit) | `PriorityBadge`, `TaskForm`, `StatusActions`, страница `Dashboard`, разбор тегов |

Генератор XML-комментариев OpenAPI (`Microsoft.AspNetCore.OpenApi.SourceGenerators`) отключён в `TaskFlow.Api.csproj`:
XML-комментариев в проекте нет, а сгенерированный им код попадал в сборку и в отчёт покрытия.

CI: `.github/workflows/ci.yml` на каждый PR и push в main выполняет build, test и публикует отчёт покрытия как артефакт.

## Решения по API

- `pageSize` больше 100 (или меньше 1) даёт `400 ValidationProblem` с понятным сообщением, а не молча обрезается.
- Чужая задача или проект по id даёт `404`, а не `403`, чтобы не раскрывать существование объекта.
- Удаление проекта с задачами даёт `409 Project has tasks`.
- Список задач по умолчанию: по сроку (без срока в конце), затем по приоритету от Critical к Low.
- `GET /api/dashboard` считает карточки одним набором `GROUP BY` в SQL только по задачам текущего пользователя.

## Архитектура

```mermaid
flowchart LR
    user(["Пользователь"]) --> browser["Браузер: TaskFlow.Web (Blazor WASM)"]
    browser -->|"статические файлы"| web["web: nginx :5090"]
    browser -->|"REST /api + Bearer"| api["api: ASP.NET Core :5080"]
    api --> db[("sqlserver: TaskFlowDb :1433")]
```

```mermaid
flowchart TD
    Web["TaskFlow.Web"] --> Shared["TaskFlow.Shared (DTO)"]
    Api["TaskFlow.Api"] --> Shared
    Api --> Infrastructure["TaskFlow.Infrastructure (EF Core)"]
    Api --> Domain["TaskFlow.Domain"]
    Infrastructure --> Domain
    Infrastructure --> Shared
    Shared --> Domain
```

- `TaskFlow.Domain` - сущности, правила переходов статусов (`TaskItem.ChangeStatus`), `TaskService`; не зависит от ASP.NET и EF Core.
- `TaskFlow.Infrastructure` - `TaskFlowDbContext`, конфигурации, миграции, `EfTaskRepository`, `UserTaskService` (задачи текущего пользователя, пагинация в SQL), `UserProjectService` (проекты текущего пользователя), `DashboardService`, Identity.
- `TaskFlow.Api` - контроллеры (только HTTP <-> сервис), аутентификация, CORS, ProblemDetails, health check.
- `TaskFlow.Web` - Blazor WebAssembly, `HttpTaskApiClient`, `TokenAuthStateProvider`.
- `TaskFlow.Shared` - DTO, общие для API и клиента.

## Структура репозитория

```
TaskFlow/
  src/            исходный код (Domain, Shared, Infrastructure, Api, Web)
  tests/          Domain.Tests, Api.Tests, Web.Tests
  database/       учебные T-SQL скрипты недели 4 (база TaskFlowLab)
  docker-compose.yml, .env.example
```

## Известные ограничения

- Токен хранится в localStorage (уязвим к XSS); для промышленной версии лучше cookie с HttpOnly.
- Нет восстановления пароля и подтверждения email.
- Интеграционные тесты используют SQLite, а не SQL Server. Поиск без учёта регистра и уникальность тегов без учёта регистра обеспечивает сортировка (collation) SQL Server, на SQLite эти сравнения чувствительны к регистру, поэтому в тестах не проверяются.
- `TaskFlow.Shared` ссылается на `TaskFlow.Domain` (перечисления `TaskPriority`, `TaskItemStatus` и константы длин), поэтому `TaskFlow.Web` получает Domain транзитивно. Вынести перечисления в Shared - задача v1.1.
- Проекты, созданные до миграции `AddProjectOwner`, получили `OwnerId = NULL` и не видны ни одному пользователю.
- Интерфейс на английском языке.
