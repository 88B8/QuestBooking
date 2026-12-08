# QuestBooking API

Техническая спецификация API бронирования квестов на ASP.NET Core MVC (.NET 10), EF Core 10, Npgsql 10 и PostgreSQL. Клиент просматривает каталог и расписание, регистрируется по логину и паролю, бронирует сеанс и управляет своими бронями. Администратор управляет каталогом и расписанием, отменяет и завершает брони. Новая бронь подтверждается при создании.

`quest_booking.txt` определяет прикладную схему PostgreSQL. Из `ARCHITECTURE-RULES.md` применяются правила слоёв, владения DTO, доступа к данным, аудита и коммита.

## 1. Архитектура

```text
HTTP → MVC Controller → Services.Contracts → Services
    → Repositories.Contracts → Repositories → Context.Contracts
    → QuestBookingDbContext → PostgreSQL

Коммит: Services → IUnitOfWork → тот же QuestBookingDbContext
```

Проекты имеют префикс `QuestBooking.`. Области группируются каталогами внутри проектов.

| Область | Владелец сценариев и данных |
|---|---|
| `Identity` | `users`, регистрация, вход, текущий профиль и создание первого администратора |
| `Catalog` | `locations`, `difficulties`, `genres`, `quests`, `quest_genres` |
| `Scheduling` | `sessions`, админское расписание и публичная выдача доступных сеансов |
| `Bookings` | `bookings`, цена на момент бронирования, история и переходы статусов |

| Проект | Ответственность и зависимости |
|---|---|
| `Api` | `[ApiController]`, HTTP DTO, политики доступа, маппинг, Problem Details, OpenAPI и сборка хоста. Контроллеры вызывают `Services.Contracts`. Точка сборки регистрирует реализации. |
| `Services.Contracts` | Интерфейсы сценариев, входные и выходные модели, ожидаемые результаты и ошибки. Публичные сигнатуры используют обычные типы .NET. |
| `Services` | Сценарии, проверки полномочий и инвариантов, валидаторы и границы транзакций. Зависимости от `Services.Contracts`, `Repositories.Contracts`, `Context.Contracts`, `Entities` и `Entities.Contracts`. |
| `Repositories.Contracts` | Раздельные read/write-интерфейсы, типизированные проекции и исходы записи. При необходимости используют сущности. |
| `Repositories` | LINQ, EF Core, параметризованный SQL, классификация ошибок хранения. Использует контракты репозиториев и контекста и типы сущностей. |
| `Context.Contracts` | `IReader`, `IWriter`, `IUnitOfWork`, включая границу явной транзакции. Использует `AuditActor` из `Entities.Contracts`. |
| `Context` | `QuestBookingDbContext`, Npgsql, реализация контрактов, миграции, snapshot и проверка PostgreSQL. Использует конфигурации и контракты сущностей. |
| `Entities` / `Entities.Contracts` | Состояние, доменные инварианты, перечисления, `IAuditedEntity`, `AuditActor`. Сущности используют свои контракты. |
| `Entities.Configurations` | Fluent API для сущностей. Зависит от EF Core, сущностей и их контрактов. |
| `Constants` | Константы решения по областям и назначению. Каждый потребитель добавляет прямую ссылку. |

Каждому DTO — отдельный файл в `Models/` проекта-владельца. Для HTTP использовать `Models/RequestApiModels/<Area>/` и `Models/ResponseApiModels/<Area>/`, для прикладных контрактов — `Models/RequestModels/<Area>/` и `Models/ResponseModels/<Area>/`. Контроллер извлекает доверенный контекст, преобразует DTO, вызывает один метод сервиса и формирует HTTP-ответ. Использовать файловые пространства имён, внедрение через конструктор, суффикс `Async` для асинхронного I/O и сквозной `CancellationToken`. Указать прямые `ProjectReference` при `DisableTransitiveProjectReferences`.

`IReader.Read<T>()` начинает запрос с `AsNoTracking()`. LINQ, проекция и материализация выполняются в read-репозитории. `IWriter.Track<T>()` загружает отслеживаемое состояние для изменения. Сервисы получают материализованные результаты. Один scoped-контекст обслуживает `IReader`, `IWriter` и `IUnitOfWork` в рамках попытки операции. Запись проходит через UoW. Использовать явные scoped-регистрации, `ValidateScopes`, `ValidateOnBuild` и проверку настроек на старте.

## 2. Схема PostgreSQL

### Начальная миграция

Целевая прикладная схема — восемь таблиц из приложения A. Первичная EF-миграция воспроизводит имена и типы столбцов, обязательность, defaults, PK, FK, `CHECK`, `UNIQUE`, частичные индексы и значения справочников. Сохранить `NO ACTION` на всех FK через `DeleteBehavior.NoAction`. Удалить из конвенций `ForeignKeyIndexConvention`. Хранить историю миграций в `questbooking_meta`, создать эту техническую схему мигратором до первого применения. Прикладные таблицы разместить в `public`.

Описать модель через `IEntityTypeConfiguration<T>`: `uuid ↔ Guid`, `timestamptz ↔ DateTimeOffset` с нулевым смещением при передаче Npgsql, `bigint ↔ long`, `integer ↔ int`, `boolean ↔ bool`, перечисления через `integer`. Defaults остаются серверными. Для полей с явными значениями, совпадающими с CLR-значением по умолчанию, настроить генерацию так, чтобы переданные значения сохранялись. В частности `false` в `is_active` и `is_open` должен записываться явно. Сохранить `gen_random_uuid()` для PK, поддержав явный UUID брони. `created_at` генерирует PostgreSQL и возвращает EF после вставки.

Частичные индексы описать в модели с именами и предикатами из SQL. Для обычных `UNIQUE` с nullable-столбцами сохранить PostgreSQL-ограничения и стандартную семантику нескольких `NULL`. В частности, nullable-поля с `UNIQUE` не моделировать как alternate key EF. Если модель EF представляет уникальность индексом, заменить соответствующее DDL в начальной миграции на `ADD CONSTRAINT … UNIQUE`, сохранив совпадающие имена, колонки и логическую уникальность в snapshot. Для последующих изменений этих объектов проверять операции миграции против реального типа объекта. Справочники добавить SQL-вставкой из приложения A с генерацией UUID на сервере. Транзакцией миграции управляет EF, поэтому внешние `BEGIN` и `COMMIT` из эталона опустить. [Конвенции EF Core](https://learn.microsoft.com/ef/core/modeling) · [Частичные индексы PostgreSQL](https://www.postgresql.org/docs/17/indexes-partial.html)

### Аудит и видимость

| Действие | Запись аудита |
|---|---|
| Создание | PostgreSQL выставляет `created_at`, UoW выставляет `created_by`. Поля изменения и удаления остаются `NULL`. |
| Изменение | UoW выставляет `updated_at` и `updated_by`, сохраняя поля создания. |
| Мягкое удаление | В одном UPDATE выставляются `updated_at`, `updated_by`, `deleted_at`, `deleted_by`. |
| Снятие связи квеста с жанром | Физический DELETE только для строки `quest_genres`. Обновление состава жанров и аудит квеста коммитятся вместе. |

Пример доверенного автора — `client:<uuid>`, `admin:<uuid>`, `system:registration` или `system:admin-bootstrap`. Для начальных SQL-вставок допустим `NULL`. UoW получает автора из сценария и единый момент операции из `TimeProvider`. API не принимает аудит из JSON. Прямой SQL в репозитории соблюдает те же правила.

Каждый репозиторий явно задаёт нужные предикаты видимости. Каталог квестов требует `quests.deleted_at IS NULL`, `is_active = true` и действующие локацию и сложность. Жанры мягко удалённых строк исключаются из проекции и фильтра. Публичный сеанс требует той же видимости квеста, открытого и неудалённого сеанса, `starts_at > now` и отсутствия брони, удовлетворяющей `one_booking_per_session`. Админские чтения включают неактивные квесты и закрытые сеансы, исключая мягко удалённый запрошенный ресурс. Чтение истории бронирований фильтрует саму бронь по `deleted_at`, а у клиента также по владельцу. Поля её ответа берутся из `bookings` и сохраняются после архивирования каталога.

## 3. Общий HTTP-контракт

- Все маршруты далее относительны к `/api/v1`. MVC-действия используют явные маршруты, стабильные имена операций и `ProducesResponseType` для статусов, схем и media types. Для маршрутов с UUID некорректный формат возвращает `400 invalid_request`. Использовать именованный GET-маршрут при формировании `Location`. OpenAPI доступен в Development.
- JSON — `camelCase`. Свойства запроса чувствительны к регистру. Неизвестные и повторяющиеся свойства и query-параметры отклоняются с `400 invalid_request`. Для DTO ниже `?` означает nullable. Явно отмеченные необязательные свойства могут отсутствовать. Остальные перечисленные поля запроса обязательны, в том числе nullable-поля при `PUT`. Nullable-поля ответа присутствуют со значением `null`.
- UUID передаётся строкой в формате `D` и должен быть ненулевым. Целые поля кроме денег принимают JSON-числа в диапазоне `Int32` без дробной части и экспоненты. Цена передаётся строкой из ASCII-цифр без знака, пробелов и начальных нулей, кроме `"0"`. Диапазон от `"0"` до `"9223372036854775807"`. Моменты времени передаются в RFC 3339 с `Z`, с точностью до шести дробных цифр. Ответы сериализуются в UTC.
- Текстовые поля кроме пароля обрезаются по краям. Обязательный текст должен быть непустым. У nullable-строк пустая строка даёт `400`. Лимиты строк указаны в описаниях DTO, длина измеряется в символах по `string.Length`. JSON-запросы ограничить 64 КиБ, вход и регистрацию — 8 КиБ. Действия `cancel` и `complete` принимают только пустое тело, включая запросы с chunked encoding. Для JSON-тела требуется `application/json`.
- Списки принимают `limit` от 1 до 100 (по умолчанию 20) и необязательный `cursor`. Ответ `{"items":[],"nextCursor":null}`; тип элемента задан в таблицах. Порядок: сеансы по `startsAt ASC, id ASC`, брони по `createdAt DESC, id DESC`, остальные сущности по `id ASC`. Репозиторий сравнивает ключи в PostgreSQL, выбирает `limit + 1` строку, продолжает строго после ключа последней возвращённой строки. Непрозрачный курсор подписать HMAC отдельным секретом и привязать к маршруту, нормализованным фильтрам и области доступа (публичный каталог либо роль и UUID пользователя). Повреждённый или неприменимый курсор возвращает `400 invalid_cursor`. Страницы читают текущее состояние, в том числе текущую доступность сеанса.

### Ошибки

Стандартный ответ `application/problem+json`. Поля `type`, `title`, `status`, `code`, серверный `operationId` обязательны. Для ошибок ввода допустимо `errors` со списком безопасных сообщений по именам полей. Значение `type` строится как `urn:questbooking:problem:<code>`. Серверный `operationId` коррелирует экземпляр запроса с логами.

```json
{
  "type": "urn:questbooking:problem:session_already_booked",
  "title": "Сеанс уже забронирован",
  "status": 409,
  "code": "session_already_booked",
  "operationId": "06f8f38034dd460aad5656cfe1dd8b1d"
}
```

| Статус | Код и условия |
|---|---|
| 400 | `invalid_request` для формата, привязки и валидации. `invalid_cursor` для курсора. `invalid_player_count` для несоответствия диапазону конкретного квеста. |
| 401 | `invalid_credentials` при неудачном входе. `unauthenticated` на защищённом маршруте при отсутствии или недействительности токена либо недоступном аккаунте. Защищённые маршруты выставляют `WWW-Authenticate: Bearer`. |
| 403 | `forbidden` при действующем аккаунте с неподходящей ролью. |
| 404 | `not_found` для отсутствующего или скрытого ресурса, включая чужую бронь и недоступную FK-цель в команде. |
| 409 | `login_conflict`, `email_conflict`, `name_conflict`, `session_start_conflict`, `session_not_available`, `session_already_booked`, `booking_id_conflict`, `booking_status_conflict`, `resource_in_use`. Условия приведены в соответствующих сценариях. |
| 412 | `etag_mismatch` при несовпадении версии редактируемого ресурса. |
| 413 / 415 | `request_too_large` / `unsupported_media_type`. |
| 428 | `if_match_required` при отсутствии обязательного заголовка. |
| 429 | `rate_limit_exceeded` при ограничении входа или регистрации, с `Retry-After`. |
| 503 | `database_unavailable` при временной недоступности PostgreSQL либо `transaction_retry_exhausted` после исчерпания попыток сериализации. |
| 500 | `internal_error` для неожиданного сбоя. |

Использовать общую фабрику `ApiProblems`, `InvalidModelStateResponseFactory`, MVC-фильтр и обработчики challenge, forbid и ошибок pipeline. Ожидаемые результаты сценария типизированы. Строки запроса, пароли, хеши, токены, SQL и исключения не попадают в ответы и структурированные журналы. Успех возвращается после коммита. Защищённые ответы и ответы аутентификации получают `Cache-Control: no-store`.

## 4. Identity

| Метод и маршрут | OpenAPI operationId | Вход | Успех | Ошибки сценария |
|---|---|---|---|---|
| `POST /auth/register` | `Register` | `login`, `password`, `fullName`, необязательные `email?`, `phone?` | `201`, `User`, `Location: /api/v1/users/me` | `400`, `409 login_conflict/email_conflict`, `429` |
| `POST /auth/login` | `Login` | `login`, `password` | `200`, `{accessToken, tokenType: "Bearer", expiresIn: 900}` | `400`, `401 invalid_credentials`, `429` |
| `GET /users/me` | `GetCurrentUser` | Bearer, роль клиента или администратора | `200`, `User` | `401` |

`User`: `id`, `fullName`, `phone?`, `email?`, `login?`, `role` (`client` или `admin`). `login` nullable в ответе по схеме хранения. Регистрация фиксирует роль клиента и не выдаёт токен. Логин после trim и `ToLowerInvariant()` содержит 3–64 символа из `a-z0-9._-`. Email при наличии нормализуется через trim, `ToLowerInvariant()`, синтаксическую проверку и лимит 254. `fullName` — до 200 символов, `phone` — до 40. Пароль обрабатывается без trim и нормализации, 12–128 символов при регистрации и 1–128 при входе.

Для хеширования и проверки использовать `PasswordHasher<User>` с режимом Identity V3. При успешной проверке, требующей перехеширования, сохранять новый хеш с проверкой конкурентности и повторной проверкой актуального хеша при конфликте. Для отсутствующего аккаунта использовать проверку фиксированного служебного хеша, а для отсутствующего, удалённого и неподходящего аккаунта возвращать тот же `401 invalid_credentials`. Ограничивать вход и регистрацию по адресу источника через ASP.NET Core Rate Limiting. Настроить размер окна и число запросов через проверяемые настройки хоста.

JWT содержит `sub` с UUID, `iss`, `aud`, `iat`, `exp`. Подпись HS256 ключом из хранилища секретов, срок 15 минут, `ClockSkew = TimeSpan.Zero`. После проверки JWT на каждом защищённом запросе прочитать действующего пользователя из primary и сформировать текущую роль из `users.role`. Политика `Client` нужна для клиентских броней, `Admin` — для админских маршрутов. Идентификатор владельца берётся из этого контекста. Поиск своих броней, включая команды, ограничен владельцем уже в репозитории.

Служебная команда `bootstrap-admin` принимает имя, логин и пароль через конфигурацию среды с секретом. Создаёт первого администратора после миграции. Повтор с тем же логином действующего администратора завершается штатно без изменения данных. При занятом логине клиента, мягко удалённом совпадении или другом действующем администраторе команда завершается ошибкой. Проверка и вставка проходят в одной сериализуемой транзакции. Поле `telegram_id` остаётся nullable в PostgreSQL.

## 5. Каталог и расписание

### JSON-модели

Все ответы содержат `id`. Столбец «Поля» задаёт остальных участников ответа и поля записи по правилам следующего абзаца.

| Модель | Поля |
|---|---|
| `Location` | `name`, `city`, `address`, `metro?`, `mapUrl?`, `contactPhone?` |
| `Difficulty`, `Genre` | `name` |
| `Quest` | `locationId`, `difficultyId`, `title`, `description?`, `durationMinutes`, `minPlayers`, `maxPlayers`, `minAge`, `hasActors`, `isActive`, `genreIds` |
| `Session` | `questId`, `startsAt`, `priceKopecks`, `isOpen` |

Тела админских `POST` и `PUT` используют поля модели без `id`. В `POST` допускается пропуск nullable-полей, `minAge` (0), `hasActors` (false), `isActive` (true) и `isOpen` (true). В `PUT` сеанса тело содержит ровно `priceKopecks` и `isOpen`. Для квеста `genreIds` — обязательный массив неповторяющихся UUID, допускается `[]`. Выдавать его по возрастанию UUID.

`name`, `city`, `metro`, `title` ограничены 200 символами, `address` — 500, `description` — 8000, `mapUrl` — 2048 и должен быть абсолютным HTTPS URL, `contactPhone` — 40. Имена жанров и сложностей сохраняются после trim, их уникальность проверяется в PostgreSQL. Для квеста `durationMinutes > 0`, `minPlayers > 0`, `maxPlayers >= minPlayers`, `minAge >= 0`. Квест ссылается на неудалённые локацию, сложность и жанры. Создание сеанса требует неудалённого квеста и `startsAt > now`. Сеанс можно подготовить для неактивного квеста.

### Публичные операции

| Метод и маршрут | OpenAPI operationId | Query | Успех | Ошибки сценария |
|---|---|---|---|---|
| `GET /locations` | `ListLocations` | Пагинация | `200`, страница `Location` | `400` |
| `GET /difficulties` | `ListDifficulties` | Пагинация | `200`, страница `Difficulty` | `400` |
| `GET /genres` | `ListGenres` | Пагинация | `200`, страница `Genre` | `400` |
| `GET /quests` | `ListQuests` | Пагинация и необязательные `city`, `difficultyId`, `genreId` | `200`, страница `Quest` | `400` |
| `GET /quests/{id}` | `GetQuest` | — | `200`, `Quest` | `400`, `404` |
| `GET /quests/{id}/sessions` | `ListAvailableSessions` | Пагинация и обязательные `from`, `to` | `200`, страница `Session` | `400`, `404` |

Фильтр `city` задаёт точное совпадение после trim без учёта регистра через `lower(city) = lower(@city)`. Фильтры квестов объединяются через AND. Идентификатор фильтра без совпадений даёт пустую страницу. Для сеансов `from < to`, длительность окна до 31 суток включительно, выборка по `[from,to)` с дополнительной проверкой будущего сеанса. Для публичного списка сеансов невидимый квест возвращает `404`, видимый квест без доступных сеансов — пустую страницу.

### Админские операции

Следующая матрица применяется к каждому сегменту `locations`, `difficulties`, `genres`, `quests`, `sessions`. Для имён OpenAPI использовать единственное или множественное число из соответствующей пары `Location/Locations`, `Difficulty/Difficulties`, `Genre/Genres`, `Quest/Quests`, `Session/Sessions`. Например, `AdminListDifficulties` и `AdminUpdateDifficulty`.

| Метод и маршрут | OpenAPI operationId | Успех | Ошибки сценария |
|---|---|---|---|
| `GET /admin/{resource}` | `AdminList{Plural}` | `200`, страница соответствующих моделей | `400` |
| `POST /admin/{resource}` | `AdminCreate{Singular}` | `201`, модель, `Location` на админский GET, `ETag` | `400`, `404` для FK-цели, `409 name_conflict/session_start_conflict` для соответствующих ресурсов |
| `GET /admin/{resource}/{id}` | `AdminGet{Singular}` | `200`, модель и `ETag` | `400`, `404` |
| `PUT /admin/{resource}/{id}` | `AdminUpdate{Singular}` | `200`, модель и актуальный `ETag` | `400`, `404`, `409 name_conflict` для жанра или сложности, `412`, `428` |
| `DELETE /admin/{resource}/{id}` | `AdminArchive{Singular}` | `204` | `400`, `404`, `409 resource_in_use`, `412`, `428` |

Для всех строк требуется роль администратора. У списков только общие параметры пагинации. У `DELETE` тело пустое. `PUT` и `DELETE` принимают один сильный `If-Match` в кавычках; слабый тег, список и `*` дают `400`. Отсутствие заголовка даёт `428`. После загрузки действующего ресурса сравнить версию до проверок зависимостей и записи. Сопоставить системный `xmin` с `uint` через Npgsql `IsRowVersion()`. Формировать непрозрачный тег из UUID ресурса и версии. При конкурентном обновлении перечитать строку для различения `404` и `412`. При фактическом изменении только `genreIds` принудительно обновить строку квеста с аудитом, чтобы сменился `xmin`. При точном совпадении тела с текущим состоянием проверить `If-Match` и вернуть текущий ответ без записи. [Конкурентность в Npgsql](https://www.npgsql.org/efcore/modeling/concurrency.html)

Архивирование выполняется без каскадов. Сеанс нельзя архивировать с неудалённой `pending` или `confirmed` бронью. Квест нельзя архивировать с неудалёнными сеансами. Локацию или сложность нельзя архивировать с неудалёнными квестами. Жанр нельзя архивировать, пока он связан с неудалённым квестом. Каждый запрет даёт `409 resource_in_use`. Время и цена существующих броней следуют правилам раздела 6. Закрытие сеанса или деактивация квеста сохраняет существующие брони.

## 6. Бронирования

`Booking`: `id`, `sessionId`, `userId`, `playerCount`, `totalPrice`, `status`, `completedAt?`, `createdAt`. Цена — снимок полной цены за сеанс в копейках. Статусы PostgreSQL и JSON: `0/pending`, `1/confirmed`, `2/cancelled`, `3/completed`.

| Метод и маршрут | OpenAPI operationId | Вход | Успех | Ошибки сценария |
|---|---|---|---|---|
| `GET /bookings` | `ListMyBookings` | Пагинация | `200`, страница `Booking` | `400` |
| `GET /bookings/{id}` | `GetMyBooking` | UUID | `200`, `Booking` | `400`, `404` |
| `POST /bookings` | `CreateBooking` | `{id,sessionId,playerCount}` | `201` с `Location: /api/v1/bookings/{id}`, при точном повторе `200`; тело `Booking` | `400`, `404`, `409 booking_id_conflict/session_not_available/session_already_booked` |
| `POST /bookings/{id}/cancel` | `CancelMyBooking` | UUID, пустое тело | `200`, `Booking` | `400`, `404`, `409 booking_status_conflict` |
| `GET /admin/bookings` | `AdminListBookings` | Пагинация и необязательные `status`, `sessionId` | `200`, страница `Booking` | `400` |
| `GET /admin/bookings/{id}` | `AdminGetBooking` | UUID | `200`, `Booking` | `400`, `404` |
| `POST /admin/bookings/{id}/cancel` | `AdminCancelBooking` | UUID, пустое тело | `200`, `Booking` | `400`, `404`, `409 booking_status_conflict` |
| `POST /admin/bookings/{id}/complete` | `AdminCompleteBooking` | UUID, пустое тело | `200`, `Booking` | `400`, `404`, `409 booking_status_conflict` |

Клиентские операции требуют роли клиента, админские — роли администратора. `playerCount` — положительное целое, дополнительно проверяемое по актуальным `min_players` и `max_players` квеста включительно. `min_age` — информация каталога. Публичное API не принимает сведения о возрасте игроков.

Пример тела `POST /bookings`:

```json
{
  "id": "be4f44ca-b77b-40f3-b3f7-a8c0ad06ae74",
  "sessionId": "4639afae-0064-48b5-a8ec-ef6b7cd5b64a",
  "playerCount": 4
}
```

Тело ответа `201 Created` при цене сеанса 4500 рублей:

```json
{
  "id": "be4f44ca-b77b-40f3-b3f7-a8c0ad06ae74",
  "sessionId": "4639afae-0064-48b5-a8ec-ef6b7cd5b64a",
  "userId": "d41dbe36-6677-4e16-a597-e83f9d793c85",
  "playerCount": 4,
  "totalPrice": "450000",
  "status": "confirmed",
  "completedAt": null,
  "createdAt": "2026-12-08T11:20:30Z"
}
```

### Создание и повторы

1. Провалидировать JSON и получить текущего клиента из доверенного контекста. В транзакции подтвердить действующий аккаунт и роль, проверить запрошенный UUID брони. При действующей записи того же клиента с теми же `sessionId` и `playerCount` вернуть её текущее состояние с `200`. При использовании UUID другой операцией, в том числе чужой или мягко удалённой записью, вернуть обезличенный `409 booking_id_conflict`.
2. Для нового UUID получить сеанс, квест, локацию и сложность. Отсутствие или мягкое удаление любого ресурса даёт `404`. Закрытый или уже начавшийся сеанс и неактивный квест дают `409 session_not_available`. Нарушение размера команды даёт `400 invalid_player_count`.
3. Вставить один `Booking` с UUID клиента, FK владельца из токена, `total_price = sessions.price_kopecks`, `status = 1` и `completed_at = NULL`. Коммит и чтение серверного `created_at` предшествуют `201`. PostgreSQL гарантирует одну занимающую бронь через `one_booking_per_session`.
4. Для `23505` по PK брони или `one_booking_per_session` откатить попытку и перечитать запрошенный UUID в новом контексте. Если UUID найден, применить правила шага 1. Если его нет и сработал `one_booking_per_session`, вернуть `409 session_already_booked`. Неизвестный исход коммита при потере соединения возвращает `503`, когда ответ ещё возможен. Клиент повторяет запрос с тем же телом и UUID. Повтор может вернуть отменённую или завершённую бронь, сохраняя цену и аудит.

### Переходы

| Команда | Допустимый переход | Условие времени |
|---|---|---|
| Отмена клиентом | Своя `pending/confirmed → cancelled` | `now < starts_at` |
| Отмена администратором | `pending/confirmed → cancelled` | В любое время |
| Завершение администратором | `confirmed → completed` | `now >= starts_at` |

Команда, повторённая для уже достигнутого целевого статуса, возвращает `200` без записи после проверки доступа. Все остальные несовместимые исходные состояния и нарушения условий времени дают `409 booking_status_conflict`. При завершении сохранить `completed_at = now` вместе со статусом и аудитом. Отмена освобождает сеанс, если тот остаётся доступен по правилам расписания. Завершённая бронь занимает сеанс по предикату индекса.

### Граница транзакции

Использовать `SERIALIZABLE` для создания брони и сеанса, переходов брони, изменений квеста и сеанса, архивирования и других команд с проверкой FK-целей или зависимостей. Все чтения для принятия решения, проверки и изменения должны находиться в одной транзакции на primary. Сериализация определяет порядок конкурирующих команд. Например, бронь, логически созданная до закрытия, сохраняется. В порядке, где закрытие произошло первым, новая бронь отклоняется. При каждом повторе операции заново получить время и перечитать данные.

Класс `40001` обрабатывать повтором всей прикладной операции с новым scope, контекстом и транзакцией. Лимит — три попытки суммарно, затем `503 transaction_retry_exhausted`. Граница повторов находится вокруг всего сценария, включая commit. При классификации конфликтов использовать SQLSTATE и имя ограничения. В частности, `sessions_active_start` отображается в `409 session_start_conflict`, уникальность имени справочника — в `409 name_conflict`. Существующие обычные `UNIQUE` продолжают резервировать значения мягко удалённых строк.

## 7. Запуск и приёмка

### Локальный запуск

Создайте отдельную пустую БД PostgreSQL и задайте настройки в PowerShell 7. Подключение и пароли вводятся интерактивно, ключи для локального сеанса генерируются отдельно.

```powershell
$env:ConnectionStrings__QuestBooking = Read-Host 'Строка подключения Npgsql' -MaskInput
$env:Jwt__Issuer = 'QuestBooking'
$env:Jwt__Audience = 'QuestBooking.Client'
$env:Jwt__SigningKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$env:Cursor__SigningKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))

dotnet run --project QuestBooking.Api --no-launch-profile -- migrate

$env:Bootstrap__Login = 'admin'
$env:Bootstrap__FullName = 'Администратор QuestBooking'
$env:Bootstrap__Password = Read-Host 'Пароль администратора (от 12 символов)' -MaskInput
dotnet run --project QuestBooking.Api --no-launch-profile -- bootstrap-admin
Remove-Item Env:Bootstrap__Password

dotnet run --project QuestBooking.Api --launch-profile http
```

Для локальной проверки откройте `http://localhost:5166/health/ready` и `http://localhost:5166/openapi/v1.json`. Для развёртывания используйте HTTPS на хосте или входном прокси и постоянные независимые ключи из хранилища секретов.

На отдельной тестовой БД можно повторить конкурентные сценарии скриптом на Python 3. Скрипт создаёт свои тестовые записи через API.

```powershell
$env:QUESTBOOKING_TEST_URL = 'http://localhost:5166'
$env:QUESTBOOKING_TEST_ADMIN_LOGIN = 'admin'
$env:QUESTBOOKING_TEST_ADMIN_PASSWORD = Read-Host 'Пароль тестового администратора' -MaskInput
python tests/verify_booking_concurrency.py
Remove-Item Env:QUESTBOOKING_TEST_ADMIN_PASSWORD
```

### Критерии приёмки

Миграции и snapshot располагаются в `QuestBooking.Context/Migrations`. Одноразовый режим `migrate` применяет их до запуска API. Доступ API к PostgreSQL использует отдельную роль с правами на операции приложения. Пароль БД, ключ JWT, секрет курсора и пароль bootstrap поступают из конфигурации среды или хранилища секретов. `/health/live` проверяет процесс, `/health/ready` — доступность PostgreSQL. Логировать `operationId`, маршрут, статус, длительность и стабильный код ошибки. Для метрик использовать ограниченную кардинальность. Отслеживать задержки HTTP и БД, конфликты бронирования, повторы сериализации и исчерпание попыток.

| Проверка | Критерий приёмки |
|---|---|
| Сборка | `dotnet build QuestBooking.sln` проходит. Публичные сценарии выполняются через MVC и контракты сервисов. DI создаёт один контекст на попытку операции. |
| Схема | В двух пустых PostgreSQL БД применить соответственно эталонный SQL и EF-миграцию. Сравнить `pg_attribute`, `pg_attrdef`, `pg_constraint`, `pg_index` и значения справочников. Сверить имена, типы, nullability, defaults, все ограничения, предикаты и набор прикладных таблиц. UUID начальных справочников генерируются независимо, сравниваются их имена. Повторный запуск мигратора не добавляет строки. EF не выявляет неприменённых изменений модели. |
| HTTP | Проверить маршруты, статусы, Swagger/OpenAPI operationId, `Location`, `ETag`, `If-Match`, `WWW-Authenticate`, Problem Details, отсутствие и `null` в JSON, неизвестные поля, недопустимые UUID и диапазоны цен. В том числе проверить `"0"`, `"9223372036854775807"` и выход за предел. |
| Доступ | Чужая бронь возвращает `404`. Удалённый клиент получает `401`. После снятия роли администратора действующий токен больше не открывает админский маршрут. Регистрация принимает только роль по умолчанию. |
| Публичное расписание | Скрываются занятые, закрытые, начавшиеся и мягко удалённые сеансы, а также сеансы скрытого квеста. Отмена возвращает будущий открытый сеанс в выдачу. Проверить границы `[from,to)`, одинаковое время начала, курсор и его связь с фильтрами. |
| Конкурентное бронирование | Два разных UUID на один сеанс дают один `201` и один `409`. Одновременный точный повтор даёт `201` и `200`, одну строку и один аудит создания. Повтор после потерянного ответа сохраняет статус и снимок цены. |
| Конкурентные изменения | Прогнать на PostgreSQL смену цены, закрытие и архивирование одновременно с бронированием, а также отмену одновременно с завершением. Проверить допустимый сериализуемый исход, целостность аудита и отсутствие второй занимающей брони. Воспроизвести `40001` и проверить новый контекст на каждой попытке. |
| Архивирование и версии | Ссылки блокируют архивирование по правилам каждого ресурса. История остаётся доступной после архива. Замена только жанров меняет тег квеста. `PUT` без изменений со старым тегом получает `412`; с текущим тегом сохраняет аудит и версию. |
| Аудит и время | PostgreSQL выставляет `created_at`. Изменение, мягкое удаление и завершение выставляют требуемые поля в UTC. Точные повторы не меняют аудит. Все временные границы сценариев проверены с управляемым `TimeProvider`. |

## Приложение A. Эталонный SQL

```sql
-- Бронирование квестов. Выполните в пустой базе PostgreSQL 13 или новее.

-- created_at заполняется автоматически. Авторов и даты изменения и удаления
-- записывает приложение. Автор хранится текстом, например admin:operator
-- или telegram:123456789. Для системных операций автор может быть NULL.
-- Мягкое удаление: UPDATE с deleted_at и deleted_by.
-- В обычных запросах учитывайте deleted_at IS NULL у связанных записей.

BEGIN;

CREATE TABLE users (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    full_name text NOT NULL,
    phone text,
    email text UNIQUE,
    telegram_id bigint UNIQUE,
    login text UNIQUE,
    password_hash text,
    -- Коды UserRole в приложении: 0 — клиент, 1 — администратор.
    role integer NOT NULL DEFAULT 0 CHECK (role IN (0, 1)),
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_by text,
    updated_at timestamptz,
    updated_by text,
    deleted_at timestamptz,
    deleted_by text
);

CREATE TABLE locations (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name text NOT NULL,
    city text NOT NULL,
    address text NOT NULL,
    metro text,
    map_url text,
    contact_phone text,
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_by text,
    updated_at timestamptz,
    updated_by text,
    deleted_at timestamptz,
    deleted_by text
);

CREATE TABLE difficulties (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name text NOT NULL UNIQUE,
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_by text,
    updated_at timestamptz,
    updated_by text,
    deleted_at timestamptz,
    deleted_by text
);

CREATE TABLE genres (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name text NOT NULL UNIQUE,
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_by text,
    updated_at timestamptz,
    updated_by text,
    deleted_at timestamptz,
    deleted_by text
);

CREATE TABLE quests (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    location_id uuid NOT NULL REFERENCES locations (id),
    difficulty_id uuid NOT NULL REFERENCES difficulties (id),
    title text NOT NULL,
    description text,
    duration_minutes integer NOT NULL CHECK (duration_minutes > 0),
    min_players integer NOT NULL CHECK (min_players > 0),
    max_players integer NOT NULL CHECK (max_players >= min_players),
    min_age integer NOT NULL DEFAULT 0 CHECK (min_age >= 0),
    has_actors boolean NOT NULL DEFAULT false,
    is_active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_by text,
    updated_at timestamptz,
    updated_by text,
    deleted_at timestamptz,
    deleted_by text
);

CREATE TABLE quest_genres (
    quest_id uuid NOT NULL REFERENCES quests (id),
    genre_id uuid NOT NULL REFERENCES genres (id),
    PRIMARY KEY (quest_id, genre_id)
);

CREATE TABLE sessions (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    quest_id uuid NOT NULL REFERENCES quests (id),
    starts_at timestamptz NOT NULL,
    price_kopecks bigint NOT NULL CHECK (price_kopecks >= 0),
    is_open boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_by text,
    updated_at timestamptz,
    updated_by text,
    deleted_at timestamptz,
    deleted_by text
);

CREATE TABLE bookings (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    session_id uuid NOT NULL REFERENCES sessions (id),
    user_id uuid NOT NULL REFERENCES users (id),
    player_count integer NOT NULL CHECK (player_count > 0),
    -- При создании брони приложение копирует сюда цену сеанса в копейках.
    total_price bigint NOT NULL CHECK (total_price >= 0),
    -- Коды BookingStatus: 0 — ожидает, 1 — подтверждена, 2 — отменена, 3 — завершена.
    status integer NOT NULL DEFAULT 0 CHECK (status IN (0, 1, 2, 3)),
    completed_at timestamptz,
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_by text,
    updated_at timestamptz,
    updated_by text,
    deleted_at timestamptz,
    deleted_by text
);

CREATE UNIQUE INDEX sessions_active_start
    ON sessions (quest_id, starts_at)
    WHERE deleted_at IS NULL;

-- Отмена или мягкое удаление брони освобождает сеанс.
CREATE UNIQUE INDEX one_booking_per_session
    ON bookings (session_id)
    WHERE status <> 2 AND deleted_at IS NULL;

INSERT INTO difficulties (name) VALUES
    ('Очень лёгкая'),
    ('Лёгкая'),
    ('Средняя'),
    ('Сложная'),
    ('Экспертная');

INSERT INTO genres (name) VALUES
    ('Детектив'),
    ('Хоррор'),
    ('Приключения'),
    ('Мистика'),
    ('Фантастика'),
    ('Фэнтези'),
    ('Исторический'),
    ('Комедия');

COMMIT;
```
