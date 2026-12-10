# TaskFlow v1.0: сценарий демонстрации

Длительность демо: 7 минут. Версия: тег `v1.0`.

## Тестовые пользователи

Только тестовые данные, это не настоящие пароли.

| Пользователь | Пароль | Данные |
|---|---|---|
| `anna@test.md` | `Demo2026!` | 2 проекта ("Клиент A", "Клиент B"), 25 задач, 3 просроченные, теги `urgent`, `client` |
| `mihai@test.md` | `Demo2026!` | пусто |

## Подготовка (за час до защиты)

```powershell
cd D:\TaskFlow
git checkout v1.0
docker compose up -d --build
docker compose ps
powershell -ExecutionPolicy Bypass -File scripts\seed-demo.ps1 -Password "Demo2026!"
```

Ожидаемо: три сервиса `healthy`/`running`, скрипт пишет `Anna: total 25, overdue 3`
(или `seed skipped`, если данные уже есть). Просроченные задачи считаются от текущей даты,
поэтому в день защиты их снова будет 3.

Открыть заранее:
- браузер, масштаб 125%: http://localhost:5090, http://localhost:5080/health, http://localhost:5080/scalar/v1;
- Visual Studio: `src/TaskFlow.Api/demo.http`, `TaskItem.cs`, `TasksController.cs`, `UserTaskService.cs`, `DashboardService.cs`; шрифт редактора 16+;
- терминал в `D:\TaskFlow`, крупный шрифт;
- режим "Не беспокоить", лишние программы закрыты.

## Шаги

| # | Время | Действие | Ожидаемый результат | Требования |
|---|---|---|---|---|
| 1 | 0:30 | Терминал: `docker compose ps`, затем открыть http://localhost:5080/health | 3 сервиса, `sqlserver` healthy; JSON со `"status": "Healthy"` | NFR-06 |
| 2 | 0:30 | Открыть http://localhost:5090/tasks без входа; войти как Анна | Переход на `/login`; после входа открывается `/dashboard`, в шапке e-mail Анны | FR-02, FR-04 |
| 3 | 0:45 | Дашборд Анны | All 25, To do 16, In progress 5, Done 4; Low 5, Medium 8, High 8, Critical 4; Overdue 3: "Согласовать договор", "Квартальный отчёт", "Оплатить хостинг" (самая старая первая) | FR-23, FR-24, FR-17 |
| 4 | 1:15 | New task: нажать Save с пустым названием; затем "Подготовить демо", High, срок завтра, Tags: `Urgent, демо` | Ошибка у поля Title до отправки запроса; задача создана, toast; в списке метки `urgent` (существующий тег, не дубликат) и `демо`; на дашборде All 26 | FR-10, FR-18, NFR-04 |
| 5 | 1:00 | Открыть новую задачу: Start -> Complete -> Reopen. В `demo.http` выполнить запросы 1, 2, 3 | В Todo видны только Start и Complete, в In progress только Complete, в Done только Reopen; Completed появляется и исчезает; запрос 3 ("Начать" для Done) даёт 409 ProblemDetails "Invalid status transition" | FR-14, FR-15, NFR-03 |
| 6 | 1:00 | Tasks: просроченные строки выделены (цвет, ⚠, "Overdue"); фильтр Priority = High, поиск "отчёт"; сбросить фильтры, перейти на страницу 2; F12 -> Network | "Квартальный отчёт" найден; "Showing 21-26 of 26"; в Network запрос `api/tasks?page=2...` с `items` и `totalCount` | FR-16, FR-17, FR-19, FR-20, FR-21 |
| 7 | 1:00 | Выйти, войти как Михай; в `demo.http` запросы 4, 5, 6, 7 | Пустой дашборд "No overdue tasks."; GET и DELETE задачи Анны с токеном Михая дают 404; дашборд Михая нули | FR-03, FR-25, FR-26 |
| 8 | 1:00 | IDE: `TaskItem.ChangeStatus` и `Complete`, `TasksController`, `UserTaskService.GetPageAsync`, `DashboardService.GetAsync` | Правила переходов в домене; контроллер без DbContext; `AsNoTracking` + `Where(OwnerId)`; `GroupBy` + `Count` в SQL | NFR-02, NFR-09 |

Дополнительно, если остаётся время: Projects -> Delete у "Клиент A" -> toast "contains tasks and cannot be deleted" (FR-08, 409).

## Запасной план

- Правило: не отлаживать на защите. Если шаг не работает, сказать "Переключаюсь на запись" и показать этот шаг на видео.
- Видео демо: `submissions/week-10/demo.mp4` (лежит локально, открывается без интернета).
- Скриншоты: `submissions/week-10/coverage.png`, `pr-review.png`, `dashboard.png`, скриншоты недель 8-9 (`conflict-409.png`, `unauthorized-401.png`, `clean-clone-ps.png`).
- `docker compose ps` показывает не все сервисы: `docker compose up -d` ещё раз, подождать 30 секунд.
- Нет данных Анны: повторно запустить `seed-demo.ps1` (он идемпотентный).
- Не входит Анна: зарегистрировать нового пользователя на `/register` и показать шаги на нём.
- Порт 1433 занят локальным SQL Server: в `.env` указать `SQL_HOST_PORT=14333`.

## Тезисы ответов на вопросы комиссии

**C# и ООП**
1. Значимые и ссылочные типы: `int`/`struct` копируются целиком, `class` копирует ссылку; `var b = a` для `TaskItem` даёт две ссылки на один объект. `record` сравнивается по значению.
2. `TaskItem`, а не `Task`: конфликт с `System.Threading.Tasks.Task` в каждом `async` методе.
3. Закрытый сеттер `Status`: инвариант "Done всегда с CompletedAt", правило перехода в одном месте (`ChangeStatus`), неверный переход даёт `InvalidOperationException`.
4. Интерфейс против абстрактного класса: `ITaskRepository` (контракт, замена реализации в DI одной строкой), `TaskReport` (общий код `Render`, шаблонный метод).
5. Полиморфизм: `TaskReport.Generate` переопределяют `OverdueReport`, `ByPriorityReport`; `INotifier` с `Console`/`File`/`Composite`.
6. `await` не блокирует поток; `.Result` блокирует и может дать взаимоблокировку; `CancellationToken` передаётся до `ToListAsync`, отмена запроса к БД при закрытии страницы.

**ASP.NET Core**
7. Singleton / Scoped / Transient: приложение / запрос / каждое внедрение; `DbContext` Scoped, потому что не потокобезопасен и отслеживает изменения в пределах запроса. Демонстрация: `/api/diagnostics/lifetimes`.
8. Конвейер: `UseExceptionHandler` -> `UseCors` -> `UseAuthentication` -> `UseAuthorization` -> контроллеры. Свой middleware: `RequestTimingMiddleware`.
9. Исключение -> ProblemDetails: `AddProblemDetails` + `IExceptionHandler`; `InvalidOperationException` перехода -> 409 в контроллере; вне Development без стека (тест `Boom_UnhandledException_...`).
10. Аутентификация: `POST /api/auth/login` -> accessToken -> localStorage -> `AuthHeaderHandler` добавляет `Authorization: Bearer` -> `[Authorize]` -> `User.GetUserId()` -> `OwnerId`, никогда из тела запроса.
11. CORS: 5090 и 5080 разные источники, браузер блокирует ответ без `Access-Control-Allow-Origin`; сервер только объявляет политику из `Cors:AllowedOrigins`; curl и Postman CORS не проверяют.

**SQL**
12. 1НФ: теги не через запятую, а таблица `TaskItemTags`; 2НФ: составной ключ таблицы связи; 3НФ: имя проекта не хранится в задаче.
13. `LEFT JOIN Tasks` + `COUNT(t.Id)` + `GROUP BY p.Id, p.Name`: пустые проекты дают 0.
14. Кластерный индекс задаёт порядок строк (PK), некластерный отдельная структура; индексы `OwnerId`, `(Status, DueDate)`, `(OwnerId, Name)` у проектов; проверка через план выполнения: Seek против Scan.
15. ACID; `SaveChanges` одна транзакция: задача и её теги сохраняются вместе.
16. `WHERE` до группировки, `HAVING` после; дашборд: `SELECT Status, COUNT(*) FROM Tasks WHERE OwnerId = @id GROUP BY Status`.

**EF Core**
17. Миграция: `dotnet ef migrations add AddProjectOwner`, просмотр кода, применение при старте в Docker; конфликт снимка: удалить свою миграцию, слить, создать заново.
18. `AsNoTracking` для чтения (все GET), отслеживание для изменения и `SaveChanges`.
19. N+1: страница проектов делала 1 + 3N запросов, исправлено полем `TaskCount` через подзапрос `Count()` в одном SQL.
20. Многие-ко-многим: навигации `TaskItem.Tags` и `Tag.Tasks`, `UsingEntity("TaskItemTags")`, составной ключ `(TaskItemId, TagId)`.
21. `IQueryable` строит SQL, `IEnumerable` фильтрует в памяти; в `GetPageAsync` `Where`/`OrderBy`/`Skip`/`Take` до `ToListAsync`.

**Blazor**
22. WASM Standalone: C# в браузере, nginx отдаёт статику, честный HTTP API с токеном и CORS; минусы: размер загрузки, код клиента виден.
23. Жизненный цикл: загрузка в `OnInitializedAsync`; `StateHasChanged` при изменении извне (`AppState.OnChange` в `NavMenu`).
24. Параметры вниз, `EventCallback` вверх, каскадные значения (`AuthenticationState`, тема), `AppState` для несвязанных компонентов, отписка в `Dispose`.
25. Токен в localStorage: риск XSS, поэтому без вывода непроверенного HTML; ответ 401 -> удаление токена и переход на `/login`.

**Docker**
26. Образ шаблон, контейнер запущенный экземпляр, том `sqldata` данные вне контейнера; `down` сохраняет том, `down -v` удаляет базу.
27. Многоэтапный Dockerfile: сборка в `sdk:10.0`, запуск в `aspnet:10.0`; 467 МБ против 2.4 ГБ; слой `restore` кешируется, если `.csproj` копируются отдельно.
28. API находит базу по имени сервиса `sqlserver,1433` в сети `taskflow-net`; `service_healthy` ждёт готовности SQL Server, иначе миграции падают при старте.

**Тестирование**
29. Unit: один класс в изоляции (NSubstitute); интеграционный: весь HTTP-конвейер через `WebApplicationFactory<Program>`, база заменена на SQLite in-memory (удаляются `DbContextOptions` и `IDbContextOptionsConfiguration`).
30. Покрытие 91.4% строк: доля выполненных строк, а не проверенных сценариев; тест без Assert даёт покрытие без пользы. Тест, которым горжусь: `GetDashboard_OverdueTasks_OldestFirstAndDoneExcluded` (граничные случаи: порядок и исключение Done).
