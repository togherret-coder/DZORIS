
# MiniHttpServer

Учебный HTTP-сервер на C#.

## Возможности

- Обработка HTTP-запросов
- Раздача статических файлов
- Маршрутизация через Reflection API
- Поддержка атрибутов Controller, Get, Post
- Получение Query-параметров
- Обработка POST Body
- Отправка электронной почты через Mail.ru
- Обработка HTTP-ошибок

## Запуск

1. Открыть проект в Visual Studio.
2. Восстановить NuGet-пакеты.
3. Собрать проект.
4. Запустить MiniHttpServer.

Адрес сервера:
http://127.0.0.1:8888/connection/

## Маршруты

GET /connection/test/index
GET /connection/test/hello
GET /connection/test/greet?name=Ilyas

POST /connection/test/submit
POST /connection/auth/sendemail

## HTML-страницы

/connection/form.html
/connection/email.html

## Настройка SMTP

Для отправки писем используется MailKit.

SMTP-сервер: smtp.mail.ru
Порт: 465
Защита: SSL/TLS

Для настройки необходимо:

1. Создать пароль внешнего приложения Mail.ru.
2. Скопировать smtpsettings.example.json
   в smtpsettings.json.
3. Указать свой адрес почты и пароль приложения.
4. Запустить сервер.

Файл smtpsettings.json содержит секретные данные
и не должен публиковаться.

## HTTP-статусы

200 — успешное выполнение
400 — некорректные данные запроса
404 — маршрут не найден
502 — ошибка отправки письма

## Практика 9

1. Откройте `MiniHttpServer.sln` в Visual Studio или выполните `dotnet build MiniHttpServer.sln`. Требуется .NET 10 SDK.
2. Подключитесь к локальному SQL Server и выполните скрипт `Database/OrisDb.sql` из каталога решения. Он создаёт базу `OrisDb`, таблицы `Users` и `Products` и заполняет новые таблицы демонстрационными записями. При повторном запуске существующие записи сохраняются.
3. По умолчанию сервер подключается к `localhost` с аутентификацией Windows. Для другого экземпляра задайте строку через переменную окружения `MINIHTTPSERVER_CONNECTION_STRING` перед запуском приложения.
4. Выполните `dotnet run --project MiniHttpServer` из каталога решения. Откройте [список пользователей через ORM](http://127.0.0.1:8888/connection/user/list) или [тот же список через ADO.NET](http://127.0.0.1:8888/connection/user/listado). Префикс `/connection/` задаётся в `settings.json`.

### Проверка

`dotnet test MiniHttpServer.sln` запускает модульные тесты ORM, HTTP-фреймворка и шаблонизатора. Для двух интеграционных тестов задайте `MINIHTTPSERVER_TEST_CONNECTION_STRING` для отдельной базы SQL Server, где тестовой учётной записи разрешено создавать и удалять таблицы. Тесты проверяют весь цикл CRUD для `User` и `Product` и удаляют созданные таблицы после завершения.

```powershell
dotnet test MiniHttpServer.sln --filter TestCategory=Integration
```

### Вывод по работе с ADO.NET

Для ручного чтения `Products` вместо `Users` пришлось бы изменить SELECT, состав столбцов, вызовы методов `SqlDataReader` и создание модели. В ORM меняется только вызов, например `GetAllAsync<Product>("Products")`. Открытие соединения, выполнение команды и заполнение свойств повторно используются. ORM принимает простые имена таблиц, использует `Id` типа `int` как ключ, а данные передаёт в параметрах SQL.

Для отправки почты задайте `MINIHTTPSERVER_SMTP_USERNAME` и `MINIHTTPSERVER_SMTP_PASSWORD` локально. Учётные данные из исходного архива исключены из копии для сдачи.
