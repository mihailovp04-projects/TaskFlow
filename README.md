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

## Тесты и покрытие

```powershell
dotnet test TaskFlow.slnx
dotnet test TaskFlow.slnx --collect:"XPlat Code Coverage"
reportgenerator -reports:"tests/**/TestResults/**/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:"Html;TextSummary" -assemblyfilters:"+TaskFlow.Domain;+TaskFlow.Api"
```

| Проект | Вид тестов | Что проверяет |
|---|---|---|
| `tests/TaskFlow.Domain.Tests` | unit (xUnit + NSubstitute) | правила и переходы `TaskItem`, `TaskService` |
| `tests/TaskFlow.Api.Tests` | интеграционные (WebApplicationFactory + SQLite) | HTTP-контракт, валидация, авторизация, владение |
| `tests/TaskFlow.Web.Tests` | компонентные (bUnit) | `PriorityBadge`, валидация и ошибки сервера в `TaskForm` |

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
- `TaskFlow.Infrastructure` - `TaskFlowDbContext`, конфигурации, миграции, `EfTaskRepository`, `UserTaskService` (задачи текущего пользователя, пагинация в SQL), Identity.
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
- Интеграционные тесты используют SQLite, а не SQL Server (см. бонус с Testcontainers).
