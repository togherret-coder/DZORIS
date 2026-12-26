# Практика 10. HTTP Cookie и пользовательские сеансы

Из каталога с MiniHttpServer.sln выполните в PowerShell с .NET 10 SDK

```powershell
dotnet run --project MiniHttpServer
```

Сервер слушает http://127.0.0.1:8888/ без префикса /connection. Для остановки введите stop.

## Демонстрация

Во втором окне PowerShell выполните команды по порядку. Параметр -SkipHttpErrorCheck доступен в PowerShell 7.

```powershell
$base = 'http://127.0.0.1:8888'
$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
Invoke-RestMethod "$base/cookie/set" -WebSession $session
Invoke-RestMethod "$base/cookie/get" -WebSession $session
Invoke-RestMethod "$base/cookie/delete" -WebSession $session
Invoke-RestMethod "$base/cookie/get" -WebSession $session

(Invoke-WebRequest "$base/user/profile" -WebSession $session -SkipHttpErrorCheck).StatusCode
Invoke-RestMethod "$base/auth/login" -Method Post -WebSession $session -Body @{login='student'; password='test123'}
(Invoke-WebRequest "$base/user/profile" -WebSession $session).StatusCode
Invoke-RestMethod "$base/auth/logout" -Method Post -WebSession $session
(Invoke-WebRequest "$base/user/profile" -WebSession $session -SkipHttpErrorCheck).StatusCode
```

Первое чтение testCookie возвращает HelloWorld, после удаления значение равно null.
Профиль возвращает 401 до входа, 200 после входа и 401 после выхода. Срок сеанса составляет 30 минут. Перезапуск очищает все сеансы. Учётная запись предназначена только для практики.

## Тесты

Запустите `dotnet test MiniHttpServer.sln`. Для двух интеграционных тестов CRUD задайте переменную среды MINIHTTPSERVER_TEST_CONNECTION_STRING со строкой подключения к отдельной тестовой базе SQL Server с правами создания и удаления таблиц. Без неё эти два теста пропускаются.

Для демонстрации входа SQL Server и SMTP не требуются. Для маршрутов со списком пользователей подготовьте базу по Database/OrisDb.sql и задайте MINIHTTPSERVER_CONNECTION_STRING. Для отправки почты настройте smtpsettings.json и переменные MINIHTTPSERVER_SMTP_USERNAME и MINIHTTPSERVER_SMTP_PASSWORD.
