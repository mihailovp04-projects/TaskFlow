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

### Требования
- Windows 10/11 с WSL 2 (`wsl --install` в PowerShell от имени администратора, затем перезагрузка)
- Docker Desktop, в Settings > General включено **Use the WSL 2 based engine**
- Не меньше 4 ГБ свободной памяти для WSL (SQL Server в контейнере требует минимум 2 ГБ) и ~15 ГБ места на диске
- Свободные порты 5080, 5090 и 1433 (или другой порт для SQL, см. ниже)

### Первый запуск
```powershell
git clone <url-репозитория> TaskFlow
cd TaskFlow
Copy-Item .env.example .env
notepad .env
docker compose up -d --build
```
В `.env` задайте свой `MSSQL_SA_PASSWORD`: минимум 8 символов, 3 из 4 групп (A-Z, a-z, 0-9, символы), без `;`, `$` и `"`.
Первый запуск занимает 3-5 минут (скачивается образ SQL Server ~1.5 ГБ). Миграции базы применяются автоматически при старте API.

Проверка: `docker compose ps` показывает три сервиса `Up`, у `sqlserver` и `web` статус `(healthy)`.

### Порты и адреса
| Сервис | Адрес | Что это |
|---|---|---|
| web | http://localhost:5090 | Клиент TaskFlow (nginx), запросы `/api/` проксируются в API |
| api | http://localhost:5080 | API напрямую |
| api | http://localhost:5080/scalar/v1 | Документация API (Scalar) |
| api | http://localhost:5080/health | Состояние API и базы (JSON) |
| sqlserver | localhost,1433 | SQL Server (порт на хосте задаётся `SQL_HOST_PORT` в `.env`) |

Новая база пустая: зарегистрируйтесь на http://localhost:5090.

### Подключение SSMS
| Поле | Значение |
|---|---|
| Server name | `localhost,1433` (или `localhost,<SQL_HOST_PORT>`; порт через **запятую**) |
| Authentication | SQL Server Authentication |
| Login | `sa` |
| Password | значение `MSSQL_SA_PASSWORD` из `.env` |
| Encryption | Mandatory |
| Trust server certificate | отмечено |

### Резервная копия и восстановление
```powershell
.\scripts\backup-db.ps1
.\scripts\restore-db.ps1 .\backups\TaskFlowDb-20261206-1559.bak
```
- `backup-db.ps1` делает `BACKUP DATABASE` внутри контейнера и копирует файл в `backups\TaskFlowDb-<дата-время>.bak`. Папка `backups/` не попадает в Git.
- `restore-db.ps1` копирует указанный `.bak` в контейнер, на время восстановления останавливает API и выполняет `RESTORE DATABASE ... WITH REPLACE`.
- Если PowerShell пишет «выполнение сценариев отключено», выполните один раз: `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`.

### Полезные команды
| Команда | Что делает |
|---|---|
| `docker compose ps` | Состояние сервисов |
| `docker compose logs -f api` | Логи API в реальном времени (Ctrl+C - выйти) |
| `docker compose logs sqlserver` | Логи SQL Server |
| `docker compose stop` / `start` | Остановить / запустить без удаления |
| `docker compose down` | Остановить и удалить контейнеры. **Данные базы сохраняются** в томе `taskflow_sqldata` |
| `docker compose down -v` | ⚠️ То же **и удалить том с базой: все пользователи и задачи будут потеряны**. Перед этим сделайте `.\scripts\backup-db.ps1` |
| `docker compose up -d --build` | Пересобрать образы после изменений в коде и перезапустить |

### Типовые проблемы
| Проблема | Причина | Решение |
|---|---|---|
| `Bind for 0.0.0.0:1433 failed: port is already allocated` | Порт занят локальным SQL Server | В `.env` поставьте `SQL_HOST_PORT=14333` и подключайтесь SSMS к `localhost,14333`, либо остановите службу SQL Server (`services.msc`) |
| `Bind for 0.0.0.0:5080` или `:5090 failed` | Запущен `dotnet run` API или Web | Остановите `dotnet run` (Ctrl+C) |
| `taskflow-sql` в состоянии `Exited`, в логах `password does not meet SQL Server password policy` | Слабый пароль в `.env` | Задайте пароль по правилам выше, затем `docker compose down -v` и `docker compose up -d` |
| `dependency failed to start: container taskflow-sql is unhealthy` | Мало памяти для SQL Server | Выделите WSL не меньше 4 ГБ (`%UserProfile%\.wslconfig`, `memory=4GB`), `wsl --shutdown`, перезапустите Docker Desktop |
| Docker Desktop: `There was a problem with WSL`, `ERROR_NO_SYSTEM_RESOURCES` | Windows не хватает памяти, чтобы запустить WSL | Закройте тяжёлые программы, остановите локальный SQL Server, перезагрузите компьютер |
| `required variable MSSQL_SA_PASSWORD is missing a value` | Нет файла `.env` | `Copy-Item .env.example .env` и задайте пароль |
| `Login failed for user 'sa'` в логах API | Пароль в `.env` поменяли после первого запуска, а база в томе создана со старым | Верните старый пароль или пересоздайте базу: `docker compose down -v` и `docker compose up -d` (данные будут удалены) |
| `502 Bad Gateway` на `/api/...` | Контейнер API не запущен или упал | `docker compose logs api`, исправьте ошибку, `docker compose up -d --build api` |
| После `docker compose down/up` выкидывает на страницу входа | Ключи, которыми подписаны токены, хранятся внутри контейнера API и пересоздаются вместе с ним | Ожидаемо: войдите заново |
