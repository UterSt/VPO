# Wordition API

Wordition API — серверная часть веб-приложения для изучения иностранной лексики через чтение и интервальные повторения. Пользователь сохраняет тексты, получает переводы незнакомых слов, создаёт карточки в тематических колодах и оценивает воспроизведение слова. FSRS рассчитывает дату следующего повторения.

Целевые пользователи — учащиеся, студенты и взрослые, самостоятельно изучающие английский или русский язык. API обслуживает веб-клиент; экран чтения и клики по словам реализует frontend. Отдельный клиент: [wordition-ui](https://github.com/UterSt/wordition-ui).

## Пользовательские функции

1. Регистрация, вход и выход из учётной записи.
2. Продление сеанса с ротацией refresh-токена.
3. Создание, просмотр и удаление колод; просмотр числа карточек по состояниям.
4. Создание, чтение, редактирование и удаление текстов; импорт TXT.
5. Токенизация текста для отображения слов, чисел, пробелов и пунктуации.
6. Перевод слов между английским и русским через MyMemory.
7. Создание, просмотр, изменение и удаление карточек с переводом и контекстом.
8. Выбор карточек колоды для повторения; оценки Again / Hard / Good / Easy.

Ограничения: DOCX-ридер является заглушкой; токенизатор теряет часть символов; кэш внешних переводов отсутствует. IsPublic хранится, но публичный каталог не реализован. Расхождения зарегистрированы в [ISSUES.md](ISSUES.md).

## Стек технологий

| Компонент | Технология из файлов проекта |
|---|---|
| Язык и платформа | C#, .NET 10, net10.0 |
| HTTP API | ASP.NET Core 10, Asp.Versioning 10.0.0 |
| СУБД и ORM | PostgreSQL, EF Core 10.0.7, Npgsql.EntityFrameworkCore.PostgreSQL 10.0.1 |
| Команды/запросы | MediatR 14.1.0, CQRS |
| Аутентификация | JWT Bearer 10.0.7, PasswordHasher, SHA-256 для refresh-токенов |
| Повторения | FSRS.Core 1.0.7 |
| Документация API | Microsoft.AspNetCore.OpenApi 10.0.7, Scalar.AspNetCore.Microsoft 2.14.4 |

## Архитектура

Четыре проекта разделяют HTTP-интерфейс, прикладные сценарии, доменную модель и технические интеграции. Program.cs связывает интерфейсы с реализациями через DI. Большинство контроллеров отправляет команды/запросы в MediatR; перевод вызывает ITranslatorService напрямую.

![Архитектура Wordition API](docs/diagrams/architecture.png)

<details>
<summary>Исходник диаграммы Mermaid</summary>

```mermaid
flowchart LR
    Client[Веб-клиент / HTTP-клиент] --> API[Wordition.API: контроллеры, JWT, DI]
    API --> App[Wordition.Application: MediatR]
    App --> Domain[Wordition.Domain: сущности]
    App --> Ports[Интерфейсы репозиториев и сервисов]
    Infra[Wordition.Infrastructure: EF, токены] -. реализует .-> Ports
    Infra --> DB[(PostgreSQL)]
    API --> Translator[MyMemoryTranslatorService]
    Translator --> External[MyMemory HTTPS API]
    App --> FSRS[FSRS.Core: расписание]
    App --> Reader[Фабрика ридеров: TXT / DOCX]
```

</details>

Стрелки показывают обращения при выполнении, пунктир — реализацию интерфейсов. Ссылки проектов: API → Application и Infrastructure; Infrastructure → Application и Domain; Application → Domain. Domain зависит от FSRS.Core. Используются элементы Clean Architecture, Repository, Unit of Work, CQRS/Mediator, Factory/Strategy для файлов.

## Модули

| Расположение в src | Ответственность |
|---|---|
| Wordition.API/Program.cs | DI, CORS, JWT, middleware ошибок, миграции, OpenAPI |
| API/Controllers/AuthController | Регистрация, login, refresh, logout и cookie |
| API/Controllers/TextsController | HTTP-операции с текстами |
| API/Controllers/DecksController | Колоды, счётчики и очередь повторения |
| API/Controllers/CardsController | CRUD карточек и повторение |
| API/Controllers/TranslationController | Запрос перевода |
| Application/UseCases/Auth | Пароли, пользователи, ротация токенов |
| Application/UseCases/Texts, TextTokenizer | CRUD текстов, токенизация, фабрика и стратегии ридеров |
| Application/UseCases/Decks | Создание, чтение и удаление колод |
| Application/UseCases/Card | Карточки, вызовы FSRS, журнал повторений |
| Application/DTO, Interfaces | Контракты, маппинги, интерфейсы зависимостей |
| Infrastructure/Context, Repositories, Migrations | EF-модель, PostgreSQL, репозитории, Unit of Work |
| Infrastructure/Services | JWT/refresh и MyMemory HTTP-клиент |
| Infrastructure/ExceptionHandlers | Ответы 404, 409, 403, 502, 500 |
| Domain/Entities, Enums, ValueObjects, Exceptions | User, Deck, Text, WorditionCard, Word, WordTranslation, CardReviewLog, RefreshToken и доменные типы |

Application/Services содержит прежние AuthService, CardService и TextService. Они не зарегистрированы как активные сервисы в Program.cs; основной путь проходит через обработчики MediatR.

## Интеграции

- **PostgreSQL:** ConnectionStrings:DefaultConnection; таблицы Users, Decks, Cards, Texts, Words, WordTranslations, CardReviewLogs, RefreshTokens. Миграции выполняются до обслуживания HTTP. Удаление колоды каскадно удаляет карточки и журнал.
- **MyMemory:** Translator:BaseAddress; GET /get с q и langpair=en|ru либо ru|en. Кэширования нет. WordTranslation хранит перевод карточки. Context не передаётся провайдеру.
- **Файлы:** IFormFile читается из потока; содержимое текста сохраняется в БД. Постоянного хранилища файлов нет. TXT читается StreamReader, DOCX пока возвращает пустую строку.
- **Клиент:** Authorization: Bearer JWT; refreshToken в HttpOnly cookie с SameSite=Strict. CORS разрешает только https://wordition.kilbas.net с credentials. Для локального frontend нужно добавить его origin в Program.cs.
- **FSRS.Core:** локальная библиотека. DesiredRetention=0.9, MaximumInterval=365 дней, EnableFuzzing=true. Retention — настройка, а не измеренная эффективность обучения.

## REST API

Префикс /api/v1. Всё, кроме Auth, требует JWT. Регистр маршрутов несущественен.

| Метод | Путь | Назначение / успешный статус |
|---|---|---|
| POST | /auth/register | Регистрация / 200 |
| POST | /auth/login | JWT в теле, refresh cookie / 200 |
| POST | /auth/refresh | Новый JWT, ротация cookie / 200 |
| POST | /auth/logout | Отзыв refresh, удаление cookie / 200 |
| GET / POST | /decks | Список / создание / 200, 201 |
| GET / DELETE | /decks/{deckId} | Получение со счётчиками / удаление / 200, 204 |
| GET | /decks/{deckId}/cards | Карточки колоды / 200 |
| GET | /decks/{deckId}/cards/due | Due < UTC now + 20 минут / 200 |
| GET / POST | /cards | Все карточки / создание / 200, 201 |
| GET / PUT / DELETE | /cards/{cardId} | Получение / изменение / удаление / 200, 204, 204 |
| PUT | /cards/{cardId}/review | Оценка повторения / 200 |
| GET | /texts/all | Метаданные текстов / 200 |
| GET | /texts/{textId} | Текст с токенами / 200 |
| POST | /texts | Создание из формы / 201 |
| PUT / DELETE | /texts/{textId} | Изменение / удаление / 200, 200 |
| GET | /translation?Word=hello&OriginalLanguage=1&TargetLanguage=0 | Перевод / 200 |

Языки: 0=Russian, 1=English. Оценки: 1=Again, 2=Hard, 3=Good, 4=Easy. Состояния: 1=Learning, 2=Review, 3=Relearning. ReviewDuration — целое число; в спецификации принято измерение в миллисекундах (код единицу явно не документирует).

Для текстов используйте multipart/form-data: Title, Text, Language, IsPublic, необязательный File. JSON-тело текущий контроллер не связывает с TextRequest (получен 400). При создании File имеет приоритет над Text. При изменении используется Text; импорт файла в update не реализован. Tokens заполняется только при GET отдельного текста.

## Сборка и запуск

Нужны .NET SDK 10 и PostgreSQL. Команды PowerShell выполняются из корня репозитория. Используйте отдельную пустую БД, например wordition_dev. Пользователю БД нужны права создавать таблицы; если БД ещё отсутствует, автоматическая миграция требует CREATE DATABASE.

```powershell
dotnet restore Wordition.sln
dotnet build Wordition.sln
```

Подставьте свои настройки. Переменные окружения имеют приоритет над appsettings и user-secrets, действуют до закрытия терминала.

```powershell
$env:ConnectionStrings__DefaultConnection = 'Host=localhost;Port=5432;Database=wordition_dev;Username=postgres;Password=<ваш пароль>;'
$env:Jwt__Key = '<случайный секрет, не менее 32 байт в UTF-8>'
$env:Jwt__Issuer = 'http://localhost:5232'
$env:Jwt__Audience = 'http://localhost:5232'
$env:Translator__BaseAddress = 'https://api.mymemory.translated.net'
dotnet dev-certs https --trust
dotnet run --project src/Wordition.API --launch-profile https
```

API: https://localhost:7002. Scalar: https://localhost:7002/scalar/v1. OpenAPI: https://localhost:7002/openapi/v1.json. Документация включена в Development, который устанавливает профиль запуска. HTTP-профиль использует http://localhost:5232.

Program.cs автоматически вызывает Database.Migrate(). Для явного применения миграций при той же конфигурации:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.7
dotnet ef database update --project src/Wordition.Infrastructure --startup-project src/Wordition.API
```

Если инструмент уже установлен, установку пропустите. Можно использовать user-secrets API-проекта. Пустые Jwt:Key и пароль в appsettings.json — шаблон; настоящие значения не сохраняйте в репозитории.

Если возникает 42P07 «Users уже существует», схема БД не согласована с историей миграций. Для проверки подключите новую пустую БД; восстановление истории существующей требует отдельного сравнения схемы (DEF-09).

## Задание 1

- [Требования](docs/requirements.md): 3 бизнес-, 8 пользовательских, 27 функциональных, 7 нефункциональных; для каждого указан способ проверки.
- [Диаграмма use case](docs/diagrams/use-cases.svg), [UML-исходник PlantUML](docs/diagrams/use-cases.puml).
- [Жизненный цикл карточки](docs/card-lifecycle.md).
- [Отчёт верификации](docs/verification.md).
- [Реестр дефектов](ISSUES.md).

На 12.10.2026 сборка прошла, приложение запущено и проверено на отдельной PostgreSQL. Дефекты зарегистрированы; программный код в задании 1 не изменён.

## Задание 2

Добавлены модульные тесты с моками, интеграционные тесты с настоящей PostgreSQL и HTTP-заглушкой MyMemory, сценарии жизненного цикла карточки. Запуск из корня проекта:

```powershell
dotnet test Wordition.sln
```

Подключение к PostgreSQL нужно задать через WORDITION_TEST_POSTGRES либо ConnectionStrings:DefaultConnection в User Secrets API; переменная имеет приоритет. Наличие UserSecretsId в проекте не означает, что локальные настройки уже заполнены. Каждый интеграционный тест создаёт и удаляет свою временную БД; существующая рабочая БД не используется для данных тестов. Проверки известных дефектов включены по умолчанию и могут падать: исправление кода приложения в это задание не включено.

Срез задания 2 до расширения набора для задания 3: 116 тестов, 92 прошли, 24 выявили известные дефекты, покрытие строк 82,07%. Актуальный расширенный прогон задания 3: 121 вариант, 95 прошли, 26 выявили дефекты, покрытие 83,80%.

Структура, команды, исключения из покрытия и результаты полного прогона: [Тестирование и покрытие](docs/testing.md).

HTML-отчёт покрытия можно самостоятельно получать после каждого запуска с помощью локального ReportGenerator: `dotnet tool restore`, затем команды из раздела «Самостоятельно получать свежий HTML-отчёт покрытия» в документации тестирования. Для просмотра достаточно браузера, платная функция покрытия Rider не требуется.

## Задание 3

[Материалы задания 3](docs/lab3/README.md): план тестирования с метриками и критериями; 54 пункта чек-листа для 27 FR; 55 тест-кейсов и матрица приоритетов; новый прогон с фактическими результатами, восемью скриншотами и карточками дефектов.

Выполнены все 55 TC: 42 прошли, 13 выявили дефекты. Это 121 вариант автотестов (95 Passed, 26 Failed). Скриншоты относятся к реальному отчёту API/unit/scenario-проверок, а не к frontend. [Открыть HTML-отчёт](docs/lab3/evidence/report/index.html).

## Задание 4

[Материалы и запуск](docs/lab4/README.md): совместимость в трёх браузерных движках и мобильной эмуляции, Page Objects, Postman/Newman для 22 маршрутов, IDOR/ошибки/логирование. Фактические результаты, дефекты, скриншоты и HTML приложены.

## Задание 5

[Материалы и запуск](docs/lab5/README.md): план, реальные Locust-прогоны baseline/нагрузки/стресса/восстановления, графики и точка деградации, линтеры с исправлениями, общая матрица требований. NFR-08–11 дополняют исходную SRS.
