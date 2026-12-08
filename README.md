# QuestBooking API

Бэкенд для бронирования квестов. Клиент выбирает квест и время сеанса, администратор управляет каталогом, расписанием и бронями. Веб-интерфейс находится в отдельном репозитории [QuestBooking.Web](https://github.com/88B8/QuestBooking.Web).

## Как работает бронь

Один сеанс занимает одна команда. При создании бронь сразу подтверждается, а цена сеанса сохраняется в ней целиком. Если два клиента успеют отправить заявку на одно время, PostgreSQL пропустит только одну бронь. После отмены сеанс снова появится в расписании, если он ещё впереди и открыт.

## Локальный запуск

Понадобятся .NET 10 и пустая база PostgreSQL. В одном терминале PowerShell 7 задайте строку подключения и отдельные ключи для токенов входа и курсоров пагинации.

```powershell
$env:ConnectionStrings__QuestBooking = Read-Host "Строка подключения PostgreSQL" -MaskInput
$env:Jwt__Issuer = "QuestBooking"
$env:Jwt__Audience = "QuestBooking.Web"
$env:Jwt__SigningKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$env:Cursor__SigningKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))

dotnet run --project QuestBooking.Api --no-launch-profile -- migrate
dotnet run --project QuestBooking.Api --launch-profile http
```

Для первого входа в админку создайте учётную запись командой `bootstrap-admin`. Она принимает `Bootstrap__Login`, `Bootstrap__FullName` и `Bootstrap__Password` из окружения. Подробный пример есть в [инструкции запуска](QUESTBOOKING-API.md#локальный-запуск).

После запуска проверьте [подключение к БД](http://localhost:5166/health/ready) или откройте [OpenAPI](http://localhost:5166/openapi/v1.json). Миграция заполняет жанры и сложности. Квесты и сеансы можно добавить через админку.

## Код и проверки

Стек проекта — ASP.NET Core MVC, EF Core и Npgsql. Контроллеры отвечают за HTTP, сервисы — за правила бронирования и транзакции, репозитории — за работу с PostgreSQL. Схема БД и HTTP-контракты описаны в [спецификации API](QUESTBOOKING-API.md).

Сборка запускается командой `dotnet build QuestBooking.sln`. [Интеграционный тест](tests/verify_booking_concurrency.py) проверяет одновременные заявки, повторы запросов и изменение расписания во время бронирования. Для него нужна отдельная тестовая БД.
