# TaskFlow

Учебный менеджер задач (курс C#/.NET junior).

## Требования
- .NET SDK 10.0.x

## Сборка и запуск
dotnet build TaskFlow.slnx
dotnet run --project src/TaskFlow.ConsoleApp

## Структура
- src/TaskFlow.Domain: доменная модель (TaskItem, Project, перечисления)
- src/TaskFlow.ConsoleApp: консольное меню над списком задач в памяти

## Запуск в Docker

Требования: Docker Desktop (WSL 2).

```powershell
Copy-Item .env.example .env   # задайте свой MSSQL_SA_PASSWORD
docker compose up -d --build
```

- Клиент: http://localhost:5090
- API: http://localhost:5080 (Scalar: http://localhost:5080/scalar/v1, health: http://localhost:5080/health)
- SQL Server: localhost,14333 (sa / пароль из .env)

Остановка: `docker compose down` (данные сохраняются). Полная очистка вместе с базой: `docker compose down -v`.
