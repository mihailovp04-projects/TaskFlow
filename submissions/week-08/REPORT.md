# Неделя 08: отчёт
## Что сделано

### Лабораторная
- Шаг 0: проверил чистое рабочее дерево, сборку и ссылки между проектами (Shared → Domain, Web → Shared, Infrastructure → Domain).
- Шаг 1: в `TaskFlow.Shared/Dtos` добавил `TaskQuery` (фильтры, `Page`, `PageSize` с `[Range]`, `Search` с `[StringLength]`, метод `ToQueryString()`) и `PagedResult<T>` с `TotalPages`, `HasPrevious`, `HasNext` и `Map`.
- Шаг 2: Infrastructure получила ссылку на Shared. Новый сервис `IUserTaskService` / `UserTaskService`: в каждом запросе к `db.Tasks` стоит `OwnerId == ownerId`, список строится композицией `IQueryable` с `AsNoTracking`, `CountAsync` до `Skip/Take`, сортировка `Status`, `CreatedAt DESC`, `Id DESC`. Старые `TaskService` и репозитории остались без изменений.
- Шаг 3: `ClaimsPrincipalExtensions.GetUserId()` и новый `TasksController` на `IUserTaskService`: пользователь из токена в каждом вызове, `PagedResult<TaskDto>` в `GET /api/tasks`, правило «срок не в прошлом» только на сервере, 404 ProblemDetails для чужой и несуществующей задачи, 409 при недопустимом переходе статуса.
- Шаг 4: секция `Cors:AllowedOrigins` в `appsettings.json`, политика `WebClient` читает её, добавлены `WithExposedHeaders("Location")` и `SetPreflightMaxAge(10 мин)`. `IUserTaskService` зарегистрирован, порядок `UseCors` → `UseAuthentication` → `UseAuthorization` не менялся.
- Шаг 5: проверка без браузера: 45 задач Алисы, первая страница `45 tasks, 3 pages`, поиск и фильтр по приоритету, Боб получает 404 на задачу Алисы, preflight от `http://localhost:5090` с заголовками `Access-Control-Allow-*`, от `http://localhost:5091` без них. 11 запросов в `TaskFlow.Api.http`.
- Шаг 6: пакет `Microsoft.Extensions.Http`, `ApiProblem`, `ApiException`, `HttpTaskApiClient`. В `ITaskApiClient` поменялся только `GetTasksAsync(TaskQuery)`.
- Шаг 7: `AuthHeaderHandler` добавляет `Authorization: Bearer` и при 401 выходит и переходит на вход с `returnUrl`. `Program.cs` клиента: `AddHttpClient<ITaskApiClient, HttpTaskApiClient>` с обработчиком, обработчик Transient, `LocalStorageService` и `TokenAuthStateProvider` стали Singleton.
- Шаг 8: `FakeTaskApiClient.GetTasksAsync` реализует новую сигнатуру.
- Шаг 9: компоненты `Pager` и `SearchBox` (debounce 400 мс через `CancellationTokenSource`).
- Шаг 10: новая страница `/tasks` с таблицей, фильтрами, пагинацией, четырьмя состояниями, оптимистичной сменой статуса и пессимистичным удалением. Флажок «Hide completed», счётчик в меню и уведомление недели 7 сохранились. `ProjectList` и `ProjectDetails` переведены на `GetTasksAsync(new TaskQuery { ... })`.
- Шаг 11: `TaskForm` получил параметр `ServerErrors` и `ValidationMessageStore`, ошибки 400 от сервера показываются под своими полями. Форма уже работала через свой `EditContext` с недели 7 (подтверждение ухода по «Cancel»), поэтому код лабораторной я объединил с ним. `TaskCreate` и `TaskEdit` ловят `ApiException`, уведомления недели 7 остались в ветке успеха.
- Шаги 12-13: совместный запуск, сценарии E2E (таблица ниже), коммит лабораторной.

### Домашнее задание
1. **Страница проектов на API.** `ProjectList` работает через `HttpTaskApiClient`. Счётчики «Open tasks / All tasks» считаются тремя запросами с `PageSize = 1` на проект (все, `Todo`, `InProgress`) по `TotalCount`, поэтому они точные при любом количестве задач. Запросы по проектам идут параллельно через `Task.WhenAll`. Ошибки загрузки показываются блоком с Retry, ошибки создания блоком под формой.
2. **Конфликт имени проекта.** Сервер отвечает 409 ProblemDetails с `title: Project already exists` и именем в `detail`. В `Create` и `Update` добавлен `catch (DbUpdateException)`: если уникальный индекс отбил запрос при гонке, ответ тоже 409, а не 500. На клиенте `InvalidOperationException` из `CreateProjectAsync` кладётся в `ValidationMessageStore` поля `Name`, форма переведена с `Model` на `EditContext`. Сообщение исчезает, как только поле меняется.
3. **Задачи проекта с учётом владельца.** `GET /api/projects/{id}/tasks?page=&pageSize=` проверяет `ProjectExistsAsync` (иначе 404 ProblemDetails), затем вызывает `IUserTaskService.GetPageAsync` с `ProjectId` и id пользователя из токена и маппит через `ToDto`. Боб в проекте с задачами Алисы получает `totalCount: 0`. На `/projects` у каждого проекта кнопка «Tasks» на `/tasks?projectId={id}`.
4. **Страница деталей задачи.** Для чужой и несуществующей задачи блок «Task #… was not found» со ссылкой на список. 409 при смене статуса показывается текстом из `detail`, статус остаётся прежним. Чтобы `<select>` тоже вернул старое значение, `StatusSelector` пересоздаётся через `@key`. Ошибки сети и 5xx показываются блоком, жёлтой полосы нет.
5. **Удаление на странице деталей.** `ConfirmButton`, потом DELETE. На время запроса кнопки Edit, Delete и выбор статуса заблокированы. После успеха уведомление и переход на `/tasks`, ошибки блоком.
6. **Фильтры и страница в адресе.** `TaskList` читает `status`, `priority`, `projectId`, `search`, `page`, `pageSize` через `[SupplyParameterFromQuery]` (статус и приоритет строкой, разбор через `Enum.TryParse`). Обработчики фильтров только строят адрес через `GetUriWithQueryParameters` и вызывают `NavigateTo`, а загрузка одна, в `OnParametersSetAsync`. Пустые фильтры, страница 1 и размер 20 в адрес не пишутся. F5, «Назад» и ссылка со страницы проектов восстанавливают состояние.
7. **Компонент `AsyncView`.** Параметры `IsLoading`, `ErrorMessage`, `IsEmpty`, `OnRetry`, фрагменты `Empty` и `ChildContent`. Дополнительно `HasContent`: при повторной загрузке таблица не пропадает, а становится полупрозрачной. Используется на трёх страницах: `TaskList`, `ProjectList`, `TaskDetails`.
8. **`.http`-файл.** К 11 запросам лабораторной добавлены 6: создание проекта (201), повторное имя (409), задачи проекта (200), задачи несуществующего проекта (404), вход Боба и задача Алисы с токеном Боба (404). У каждого в заголовке ожидаемый код.
9. **Закрыл оставшиеся контроллеры задач.** `TaskTagsController` (`PUT /api/tasks/{id}/tags`) был открыт без токена и менял теги любой задачи. Добавил `[Authorize]` и проверку владельца через `IUserTaskService.GetByIdAsync`, чужая задача теперь 404. На `TaskStatsController` тоже поставил `[Authorize]`.

## Сценарии

| ID | Действие | Ожидаемо | Фактически | OK? |
|---|---|---|---|---|
| E2E-01 | Без входа открыть `/tasks` | Переход на страницу входа | Переход на `/login?returnUrl=tasks` | ✅ |
| E2E-02 | Войти как alice, открыть Tasks | 20 строк, «page 1 of 3», счётчик в меню | 54 tasks, page 1 of 3, в меню 52 | ✅ |
| E2E-03 | Network: запросы к `api/tasks` | OPTIONS 204 + GET 200, `Access-Control-Allow-Origin: http://localhost:5090`, `authorization: Bearer` | Preflight 204 с `Access-Control-Allow-Headers`, `-Methods`, `-Origin`, `-Max-Age: 600` (скриншот `preflight.png`) | ✅ |
| E2E-04 | Нажать «2» в пагинации | `page=2`, другие задачи, «page 2 of 3» | page 2 of 3, другие задачи | ✅ |
| E2E-05 | Быстро ввести `task 1` | Один запрос после паузы, 11 задач, страница 1 | Список обновился после паузы, задачи с `task 1` | ✅ |
| E2E-06 | Очистить поиск, статус Done | Задача Done или «No tasks match the filters» | Как ожидалось | ✅ |
| E2E-07 | Clear filters | Полный список, поиск пустой | Полный список | ✅ |
| E2E-08 | To do → In progress | Статус сразу, PATCH 204, после F5 сохранён | Статус сохранился после F5 | ✅ |
| E2E-09 | Done → In progress | Откат к Done, жёлтое сообщение из `detail` | Статус вернулся к Done, жёлтое сообщение | ✅ |
| E2E-10 | Остановить API, сменить статус | Откат и «was not saved» | Откат, сообщение «was not saved» | ✅ |
| E2E-11 | New task со вчерашним сроком | POST 400, «Due date cannot be in the past.» под полем | Сообщение под полем Due date | ✅ |
| E2E-12 | Срок на завтра, Create | POST 201, переход на детали | Задача создана, открылись детали | ✅ |
| E2E-13 | Edit, приоритет Critical, Save | PUT 204, новый приоритет на деталях | Приоритет Critical | ✅ |
| E2E-14 | Боб открывает `/tasks/{id}` и `/tasks/{id}/edit` Алисы | Список Боба пуст, обе страницы «not found», GET 404 | «Task #57 was not found» (скриншот `not-found-404.png`) | ✅ |
| E2E-15 | Испортить `accessToken` в localStorage | GET 401, выход, `taskflow.auth` удалён, страница входа | 401 в Console, Local Storage пуст, страница входа (скриншот `unauthorized-401.png`) | ✅ |
| E2E-16 | Delete → Yes в списке | DELETE 204, задача исчезла, уведомление | Задача удалена, зелёное уведомление | ✅ |
| E2E-17 | Источник CORS 5091 в API | `blocked by CORS policy`, «The API is not reachable» с Retry | Блок «The API is not reachable», ошибка CORS в Console; вернул 5090 | ✅ |
| H-01 | Открыть `/projects` | Список проектов, точные счётчики Open/All | Список и счётчики | ✅ |
| H-02 | Создать проект с уже существующим именем `inbox` | 409, сообщение под полем Name, без красного блока | «A project named 'inbox' already exists.» под полем (скриншот `conflict-409.png`) | ✅ |
| H-03 | `.http` №12-13: новый проект, потом то же имя | 201, затем 409 `Project already exists` | 201 и 409 | ✅ |
| H-04 | `.http` №14-15: задачи проекта и проекта 999999 | 200 `PagedResult`, затем 404 ProblemDetails | 200 и 404 | ✅ |
| H-05 | `.http` №16-17: Боб запрашивает задачу Алисы | 404, а не 403 | 404 | ✅ |
| H-06 | Кнопка «Tasks» у проекта на `/projects` | `/tasks?projectId={id}`, фильтр по проекту выбран | Адрес с `projectId=2`, выбран проект TaskFlow (скриншот `filters-url.png`) | ✅ |
| H-07 | Выбрать статус, приоритет, проект, поиск | Всё в адресе, пустые фильтры отсутствуют | `/tasks?status=Todo&priority=Low&projectId=2&search=task1` (скриншот `filters-url.png`) | ✅ |
| H-08 | F5 и «Назад» на списке с фильтрами | Фильтры восстанавливаются | Фильтры на месте | ✅ |
| H-09 | Детали своей задачи: Done → In progress | Сообщение из `detail`, статус Done, без жёлтой полосы | Жёлтое сообщение, статус Done | ✅ |
| H-10 | Детали: Delete task → Yes | DELETE 204, уведомление, переход на `/tasks` | Уведомление, переход на список | ✅ |

## Затраченное время

| Часть | Часы |
|---|---|
| Теория | 6 |
| Лабораторная: часть A, сервер (шаги 0-5) | 3,1 |
| Лабораторная: часть B, клиент (шаги 6-11) | 3,5 |
| Лабораторная: часть C, совместный запуск и сдача (шаги 12-13) | 0,8 |
| ДЗ: `ProjectsController` (409, `DbUpdateException`, задачи проекта) | 1,5 |
| ДЗ: `.http`-запросы | 0,5 |
| ДЗ: компонент `AsyncView` | 1 |
| ДЗ: страница проектов (счётчики, 409 под полем) | 1,5 |
| ДЗ: страница деталей задачи (404, 409, удаление) | 1,5 |
| ДЗ: фильтры и страница в адресе | 2 |
| ДЗ: закрытие `TaskTagsController` и `TaskStatsController` | 0,5 |
| Отчёт, сценарии и скриншоты | 1,5 |
| **Итого** | **23,4** |

## Проблемы и как я их решил
- **Ответы запросов не подставлялись в `.http`-файле.** Visual Studio выдавала `HTTP0012: Unable to evaluate expression 'login.response.body.$.accessToken'` на строках `@token = ...` и `@createdId = ...` вверху файла. Моя версия VS не умеет класть ответ именованного запроса в переменную уровня файла. Убрал эти две переменные и подставил выражения `{{login.response.body.$.accessToken}}` и `{{created.response.body.$.id}}` прямо в запросы. Запросы выполняю по порядку: сначала вход и создание задачи, потом остальные.
- **Теги чужой задачи можно было поменять без токена.** При проверке остальных контроллеров нашёл, что `TaskTagsController` (`PUT /api/tasks/{id}/tags`) с недели 4 был без `[Authorize]` и работал через старый `ITaskTagService`, который ничего не знает о владельце. Боб и даже аноним получали бы 204 на задачу Алисы. Добавил `[Authorize]` и перед изменением проверку `IUserTaskService.GetByIdAsync(User.GetUserId(), id)`, чужая задача теперь 404, как в `TasksController`.

## Ответы на вопросы для самопроверки

**1. Почему запрос GET /api/tasks из Blazor вызывает preflight, а тот же запрос из .http-файла нет?**

Preflight это проверка браузера: перед запросом на другой origin (5090 и 5080 различаются портом) он спрашивает сервер через `OPTIONS`, можно ли. Наш GET не «простой», потому что в нём заголовок `Authorization`, которого нет в безопасном списке. Файл `.http`, curl и Postman это не браузер, правила CORS они не применяют и отправляют запрос сразу.

**5. Зачем AuthHeaderHandler регистрируется как Transient, а TokenAuthStateProvider как Singleton?**

`AuthHeaderHandler` входит в цепочку обработчиков, которую создаёт и пересобирает `IHttpClientFactory`, и у каждого экземпляра своя ссылка на следующий обработчик. Если сделать его Singleton, фабрика попытается вставить один и тот же объект в несколько цепочек и упадёт с `The 'InnerHandler' property must be null`. Провайдер Singleton, потому что фабрика создаёт обработчики в своей области DI: со Scoped обработчик получил бы свой экземпляр провайдера, вызвал бы на нём выход, а меню и `AuthorizeView` об этом не узнали бы. В WASM одна вкладка значит один пользователь, поэтому общий экземпляр безопасен.

**6. Почему чужая задача возвращает 404, а не 403? В каком случае 403 уместен?**

Ответ 403 сообщает, что задача с таким id существует, просто она не твоя. Перебирая id, можно узнать, какие задачи есть и сколько их. На 404 чужая задача выглядит так же, как несуществующая, и ничего не раскрывает. 403 уместен, когда о ресурсе и так все знают, а прав на действие нет, например обычный пользователь открывает административный раздел.

**8. Что произойдёт, если вызвать CountAsync после Skip/Take? А если не указать OrderBy?**

После `Skip/Take` в запросе остаётся только одна страница, поэтому `TotalCount` будет не больше размера страницы, и пагинация решит, что страница всего одна. Без `OrderBy` SQL Server не обещает порядок строк, и при переходе между страницами одна задача может попасть на две страницы, а другая ни на одну. EF Core ещё и предупреждает об этом. Поэтому мы сортируем и последним ключом ставим уникальный `Id`.

**11. Почему смена статуса оптимистичная, а удаление пессимистичное?**

Смена статуса почти всегда успешна и легко откатывается: запомнили старую копию строки и при ошибке вернули её. Пользователь видит результат сразу. Удаление необратимо для пользователя: если показать, что задача исчезла, а потом вернуть её из-за ошибки, это пугает сильнее, чем подождать полсекунды ответа сервера. Поэтому сначала подтверждение и запрос, и только после успеха задача пропадает.

## Скриншоты
- `preflight.png`: Network, preflight `tasks?page=1&pageSize=20` со статусом 204 и заголовками `Access-Control-Allow-Headers`, `-Methods`, `-Origin: http://localhost:5090`, `-Max-Age: 600`.

![preflight](preflight.png)

- `conflict-409.png`: страница проектов, повторное имя `inbox`, сообщение «A project named 'inbox' already exists.» под полем Name.

![conflict409](conflict-409.png)

- `not-found-404.png`: Боб открывает `/tasks/57` Алисы, блок «Task #57 was not found».

![notfound404](not-found-404.png)

- `unauthorized-401.png`: после порчи токена ответ 401, выход, пустой Local Storage и страница входа.

![unauthorized401](unauthorized-401.png)

- `filters-url.png`: адрес `/tasks?status=Todo&priority=Low&projectId=2&search=task1`, фильтры выбраны в полях.

![filtersurl](filters-url.png)
