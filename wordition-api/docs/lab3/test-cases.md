# Тест-кейсы Wordition API — задание 3

55 самостоятельных описаний. Источник данных: [cases.json](cases.json); связь с чек-листом и FR — [матрица](traceability.md). Итоги сформированы из нового [tests.trx](evidence/tests.trx), а не выставлены вручную.

Общие предусловия: код текущей версии собран; для Integration/Scenario доступна PostgreSQL с CREATE DATABASE; каждый вариант использует собственную временную БД и миграции. HTTP выполняется через WebApplicationFactory/TestServer, MyMemory — через транспортную заглушку. Для Unit PostgreSQL не нужна, зависимости заменены моками. Все пароли/ключи в описании — искусственные тестовые данные. Любой пользователь/объект создаётся внутри текущего случая, результаты других TC не используются.

Для воспроизведения одного кейса: `dotnet test Wordition.sln --filter FullyQualifiedName~ИМЯ_МЕТОДА` (имя указано ниже). Ожидания нормативны и не заменяются фактическими дефектами. Если первое утверждение упало, последующие проверки этого варианта не считаются выполненными.

<a id="tc-01"></a>
## TC-01 — Границы регистрации

- **Приоритет:** H. **Требования:** FR-01.
- **Модуль/подмодуль:** Учётные записи и доступ / Integration.
- **Исходные данные:** login: ab / abc / 20 / 21 символ; password: 7 / 8 символов; валидный email.value
- **Исполнение:** `Registration_LengthBoundaries_ReturnExpectedStatus`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Для каждого набора создать отдельную БД.
2. POST /api/v1/auth/register.
3. Проверить HTTP-статус и количество Users.

**Ожидаемый результат:** 400 для login 2/21 и пароля 7; 200 для login 3/20 и пароля 8; при отказе Users пустая.

**Статус:** Passed; вариантов: 5. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.Registration_LengthBoundaries_ReturnExpectedStatus(login: "abc", password: "12345678", expected: 200)` — **Passed**, 00:00:00.5738707.
- `Wordition.Tests.Integration.ApiIntegrationTests.Registration_LengthBoundaries_ReturnExpectedStatus(login: "ab", password: "Password123!", expected: 400)` — **Passed**, 00:00:00.1887377.
- `Wordition.Tests.Integration.ApiIntegrationTests.Registration_LengthBoundaries_ReturnExpectedStatus(login: "abc", password: "1234567", expected: 400)` — **Passed**, 00:00:00.1476125.
- `Wordition.Tests.Integration.ApiIntegrationTests.Registration_LengthBoundaries_ReturnExpectedStatus(login: "abcdefghijklmnopqrst", password: "12345678", expected: 200)` — **Passed**, 00:00:00.4316442.
- `Wordition.Tests.Integration.ApiIntegrationTests.Registration_LengthBoundaries_ReturnExpectedStatus(login: "abcdefghijklmnopqrstu", password: "12345678", expected: 400)` — **Passed**, 00:00:00.1113452.

**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-02"></a>
## TC-02 — Дубликат, неверные реквизиты и отсутствие refresh

- **Приоритет:** H. **Требования:** FR-02, FR-03, FR-04, FR-27.
- **Модуль/подмодуль:** Учётные записи и доступ / Integration.
- **Исходные данные:** Зарегистрированный reader; неверный пароль; отсутствующий missing; клиент без cookie
- **Исполнение:** `Register_DuplicateThenInvalidLogin_Return409And401`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Зарегистрировать reader и войти.
2. Повторить регистрацию reader.
3. Выполнить login с неверным паролем и неизвестным login.
4. Вызвать refresh клиентом без cookie; проверить Users.

**Ожидаемый результат:** 409; оба неверных login дают 401; refresh без cookie даёт 401; в Users одна запись.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.Register_DuplicateThenInvalidLogin_Return409And401` — **Passed**, 00:00:03.4827996.

**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-03"></a>
## TC-03 — Регистрация сохраняет проверяемый хеш

- **Приоритет:** H. **Требования:** FR-01, NFR-02.
- **Модуль/подмодуль:** Учётные записи и доступ / Unit.
- **Исходные данные:** Моки репозитория; reader / password123; reader@example.com
- **Исполнение:** `Register_NewLogin_StoresVerifiableHashAndSaves`; [исходный файл](../../tests/Wordition.Tests/Unit/AuthTests.cs).

**Шаги:**

1. Настроить захват добавляемого User.
2. Вызвать RegisterCommandHandler.
3. Проверить PasswordHasher, владельца и вызов SaveAsync.

**Ожидаемый результат:** Хеш отличается от пароля и успешно проверяется PasswordHasher; GUID непустой; сохранение ровно один раз.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.AuthTests.Register_NewLogin_StoresVerifiableHashAndSaves` — **Passed**, 00:00:00.3792898.

**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-04"></a>
## TC-04 — Валидный, отсутствующий и истёкший refresh

- **Приоритет:** H. **Требования:** FR-04.
- **Модуль/подмодуль:** Учётные записи и доступ / Unit.
- **Исходные данные:** Моки; validity=valid / missing / expired
- **Исполнение:** `Refresh_TokenValidity_RotatesOnlyActiveToken`; [исходный файл](../../tests/Wordition.Tests/Unit/AuthTests.cs).

**Шаги:**

1. Подготовить refresh с нужным сроком либо null.
2. Вызвать RefreshCommandHandler.
3. Проверить новые токены, удаление старого и сохранение.

**Ожидаемый результат:** Только valid выдаёт новую пару и отзывает старый хеш; missing/expired не выдают токены и не сохраняют изменения.

**Статус:** Passed; вариантов: 3. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.AuthTests.Refresh_TokenValidity_RotatesOnlyActiveToken(validity: "missing")` — **Passed**, 00:00:00.0223073.
- `Wordition.Tests.Unit.AuthTests.Refresh_TokenValidity_RotatesOnlyActiveToken(validity: "expired")` — **Passed**, 00:00:00.0176161.
- `Wordition.Tests.Unit.AuthTests.Refresh_TokenValidity_RotatesOnlyActiveToken(validity: "valid")` — **Passed**, 00:00:00.0343862.

**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-05"></a>
## TC-05 — Logout отзывает хеш refresh

- **Приоритет:** H. **Требования:** FR-05.
- **Модуль/подмодуль:** Учётные записи и доступ / Unit.
- **Исходные данные:** Моки; исходная cookie и её хеш
- **Исполнение:** `Logout_RemovesHashRatherThanRawCookie`; [исходный файл](../../tests/Wordition.Tests/Unit/AuthTests.cs).

**Шаги:**

1. Настроить GetHashToken.
2. Вызвать LogoutCommandHandler.
3. Проверить аргумент репозитория и SaveAsync.

**Ожидаемый результат:** Удаляется хеш, а не исходная cookie; сохранение один раз.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.AuthTests.Logout_RemovesHashRatherThanRawCookie` — **Passed**, 00:00:00.0225636.

**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-06"></a>
## TC-06 — Вход → ротация → replay → выход

- **Приоритет:** H. **Требования:** FR-03, FR-04, FR-05.
- **Модуль/подмодуль:** Учётные записи и доступ / Scenario.
- **Исходные данные:** reader / Password123!; сохранённая старая refresh cookie
- **Исполнение:** `Auth_LoginRefreshReplayLogout_PreviousRefreshCannotBeReused`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiScenarios.cs).

**Шаги:**

1. Зарегистрироваться и войти.
2. Обновить сеанс действующей cookie.
3. Повторить старую cookie независимым клиентом.
4. Выполнить logout, refresh после logout и повторный logout.
5. Проверить таблицу RefreshTokens.

**Ожидаемый результат:** refresh=200; replay=401; logout=200; refresh после выхода=401; повтор logout=200; RefreshTokens пустая.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiScenarios.Auth_LoginRefreshReplayLogout_PreviousRefreshCannotBeReused` — **Passed**, 00:00:03.1986024.

**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-07"></a>
## TC-07 — Защищённые API без JWT

- **Приоритет:** H. **Требования:** FR-06.
- **Модуль/подмодуль:** Учётные записи и доступ / Integration.
- **Исходные данные:** GET cards, texts/all, decks, translation; JWT отсутствует
- **Исполнение:** `ProtectedEndpoints_WithoutToken_Return401`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Создать HTTP-клиент без Authorization.
2. Выполнить каждый GET /api/v1/{path}.
3. Проверить статус и счётчик MyMemory-заглушки.

**Ожидаемый результат:** Все четыре маршрута возвращают 401; внешних запросов нет.

**Статус:** Passed; вариантов: 4. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.ProtectedEndpoints_WithoutToken_Return401(path: "decks")` — **Passed**, 00:00:00.2594350.
- `Wordition.Tests.Integration.ApiIntegrationTests.ProtectedEndpoints_WithoutToken_Return401(path: "translation?Word=hello&OriginalLanguage=1&TargetLa"···)` — **Passed**, 00:00:00.0184956.
- `Wordition.Tests.Integration.ApiIntegrationTests.ProtectedEndpoints_WithoutToken_Return401(path: "cards")` — **Passed**, 00:00:00.0255986.
- `Wordition.Tests.Integration.ApiIntegrationTests.ProtectedEndpoints_WithoutToken_Return401(path: "texts/all")` — **Passed**, 00:00:00.0289150.

**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-08"></a>
## TC-08 — Подпись и содержимое JWT

- **Приоритет:** H. **Требования:** FR-03, NFR-02.
- **Модуль/подмодуль:** Учётные записи и доступ / Unit.
- **Исходные данные:** Тестовый ключ; пользователь с email / без email
- **Исполнение:** `Jwt_GeneratedToken_HasValidSignatureOwnerExpiryAndOptionalEmail`; [исходный файл](../../tests/Wordition.Tests/Unit/TokenFileAndErrorTests.cs).

**Шаги:**

1. Сгенерировать JWT через TokenService.
2. Проверить подпись, issuer, audience и срок.
3. Сравнить claims с пользователем.

**Ожидаемый результат:** HS256; корректные userId/login/email; срок около 30 минут; проверка подписи успешна.

**Статус:** Passed; вариантов: 2. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TokenFileAndErrorTests.Jwt_GeneratedToken_HasValidSignatureOwnerExpiryAndOptionalEmail(hasEmail: True)` — **Passed**, 00:00:00.2944030.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.Jwt_GeneratedToken_HasValidSignatureOwnerExpiryAndOptionalEmail(hasEmail: False)` — **Passed**, 00:00:00.0030042.

**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-09"></a>
## TC-09 — Refresh случайный, URL-safe и хешируется SHA-256

- **Приоритет:** H. **Требования:** NFR-02.
- **Модуль/подмодуль:** Учётные записи и доступ / Unit.
- **Исходные данные:** Два вызова TokenService
- **Исполнение:** `Refresh_Generation_ReturnsDistinctUrlSafeCookiesAndSha256Hashes`; [исходный файл](../../tests/Wordition.Tests/Unit/TokenFileAndErrorTests.cs).

**Шаги:**

1. Сгенерировать две пары refresh/hash.
2. Проверить различие, допустимые символы и длину cookie.
3. Независимо вычислить SHA-256 и сравнить.

**Ожидаемый результат:** Cookie различны, состоят из URL-safe символов; сохранённый хеш равен SHA-256.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TokenFileAndErrorTests.Refresh_Generation_ReturnsDistinctUrlSafeCookiesAndSha256Hashes` — **Passed**, 00:00:00.0147632.

**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-10"></a>
## TC-10 — Secure у refresh cookie по HTTPS

- **Приоритет:** H. **Требования:** NFR-03.
- **Модуль/подмодуль:** Учётные записи и доступ / Integration.
- **Исходные данные:** Валидный пользователь; HTTPS test host
- **Исполнение:** `Auth_HttpsLogin_RefreshCookieHasSecureAttribute`; [исходный файл](../../tests/Wordition.Tests/Integration/KnownApiDefects.cs).

**Шаги:**

1. Войти через HTTPS-клиент.
2. Разобрать атрибуты Set-Cookie без сохранения токена в отчёт.

**Ожидаемый результат:** Refresh cookie содержит Secure.

**Статус:** Failed; вариантов: 1. Дефект: [DEF-10](defects.md#def-10).

**Фактический результат:**

- `Wordition.Tests.Integration.KnownApiDefects.Auth_HttpsLogin_RefreshCookieHasSecureAttribute` — **Failed**, 00:00:02.1268667.

```text
Refresh cookie must have Secure on HTTPS (DEF-10).
```


**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-11"></a>
## TC-11 — Уникальность login на границе PostgreSQL

- **Приоритет:** H. **Требования:** FR-02.
- **Модуль/подмодуль:** Учётные записи и доступ / Integration.
- **Исходные данные:** Чистая БД с реальной миграцией
- **Исполнение:** `Registration_LoginUniqueness_IsEnforcedByDatabase`; [исходный файл](../../tests/Wordition.Tests/Integration/Lab3AcceptanceTests.cs).

**Шаги:**

1. Открыть PostgreSQL тестовой БД.
2. Прочитать pg_index/pg_attribute для Users.Login.
3. Проверить действующий уникальный одноколоночный индекс.

**Ожидаемый результат:** Для Users.Login существует уникальный индекс. Проверка схемы подтверждает защиту на уровне БД; саму гонку HTTP этот кейс не моделирует.

**Статус:** Failed; вариантов: 1. Дефект: [DEF-11](defects.md#def-11).

**Фактический результат:**

- `Wordition.Tests.Integration.Lab3AcceptanceTests.Registration_LoginUniqueness_IsEnforcedByDatabase` — **Failed**, 00:00:00.1519342.

```text
Users.Login has no single-column unique index (DEF-11); concurrency protection is absent at the database boundary.
```


**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-12"></a>
## TC-12 — Отклонение пустого и пробельного имени колоды

- **Приоритет:** H. **Требования:** FR-07.
- **Модуль/подмодуль:** Колоды / Integration.
- **Исходные данные:** name=пустая строка / три пробела
- **Исполнение:** `Deck_EmptyOrWhitespaceName_Return400`; [исходный файл](../../tests/Wordition.Tests/Integration/KnownApiDefects.cs).

**Шаги:**

1. Войти.
2. POST /api/v1/decks с каждым именем.

**Ожидаемый результат:** 400; колода не должна создаваться.

**Статус:** Failed; вариантов: 2. Дефект: [DEF-05](defects.md#def-05).

**Фактический результат:**

- `Wordition.Tests.Integration.KnownApiDefects.Deck_EmptyOrWhitespaceName_Return400(name: "")` — **Failed**, 00:00:01.1866270.

```text
Assert.Equal() Failure: Values differ
Expected: BadRequest
Actual:   Created
```

- `Wordition.Tests.Integration.KnownApiDefects.Deck_EmptyOrWhitespaceName_Return400(name: "   ")` — **Failed**, 00:00:04.4476159.

```text
Assert.Equal() Failure: Values differ
Expected: BadRequest
Actual:   Created
```


**Доказательства:** [скриншот модуля](evidence/screenshots/decks.png), [HTML-отчёт](evidence/report/decks.html), [TRX](evidence/tests.trx).

<a id="tc-13"></a>
## TC-13 — Статистика трёх состояний и изоляция списка колод

- **Приоритет:** H. **Требования:** FR-07, FR-08, FR-18.
- **Модуль/подмодуль:** Колоды / Integration.
- **Исходные данные:** У A три карточки Learning/Review/Relearning; у B отдельная колода
- **Исполнение:** `Deck_ThreeStates_CountsAndListsOnlyOwnerCards`; [исходный файл](../../tests/Wordition.Tests/Integration/Lab3AcceptanceTests.cs).

**Шаги:**

1. Создать колоду A и три карточки; состояния двух карточек подготовить в тестовой БД.
2. Создать колоду B.
3. Получить колоду A, список колод A и карточки выбранной колоды.

**Ожидаемый результат:** Создание колоды даёт 201 и GUID; счётчики 3/1/1/1; список A содержит только свою колоду; возвращаются три ожидаемых GUID карточек.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.Lab3AcceptanceTests.Deck_ThreeStates_CountsAndListsOnlyOwnerCards` — **Passed**, 00:00:10.4217281.

**Доказательства:** [скриншот модуля](evidence/screenshots/decks.png), [HTML-отчёт](evidence/report/decks.html), [TRX](evidence/tests.trx).

<a id="tc-14"></a>
## TC-14 — Чужие тексты и колоды недоступны

- **Приоритет:** H. **Требования:** FR-08, FR-09, FR-14, FR-15.
- **Модуль/подмодуль:** Колоды / Integration.
- **Исходные данные:** Объекты A; отдельный вошедший B
- **Исполнение:** `TextAndDeck_ForeignUser_CannotReadEditOrDelete`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Создать текст и колоду A.
2. Клиентом B прочитать/удалить колоду и прочитать/изменить/удалить текст.
3. Получить список текстов B и перечитать текст A.

**Ожидаемый результат:** Все операции B по чужим GUID дают 404; список B пуст; заглавие текста A не изменилось.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.TextAndDeck_ForeignUser_CannotReadEditOrDelete` — **Passed**, 00:00:03.9597585.

**Доказательства:** [скриншот модуля](evidence/screenshots/decks.png), [HTML-отчёт](evidence/report/decks.html), [TRX](evidence/tests.trx).

<a id="tc-15"></a>
## TC-15 — Отсутствующая колода не меняет данные

- **Приоритет:** H. **Требования:** FR-09, FR-16.
- **Модуль/подмодуль:** Колоды / Unit.
- **Исходные данные:** Моки; отсутствующий GUID; get / delete / create-card
- **Исполнение:** `MissingDeck_ThrowsAndDoesNotWrite`; [исходный файл](../../tests/Wordition.Tests/Unit/TextAndCardTests.cs).

**Шаги:**

1. Вернуть null из репозитория колод.
2. Вызвать соответствующий обработчик.
3. Проверить исключение и отсутствие SaveAsync.

**Ожидаемый результат:** NotFoundException; данные не сохраняются.

**Статус:** Passed; вариантов: 3. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TextAndCardTests.MissingDeck_ThrowsAndDoesNotWrite(operation: "get")` — **Passed**, 00:00:00.0093337.
- `Wordition.Tests.Unit.TextAndCardTests.MissingDeck_ThrowsAndDoesNotWrite(operation: "add-card")` — **Passed**, 00:00:00.0190023.
- `Wordition.Tests.Unit.TextAndCardTests.MissingDeck_ThrowsAndDoesNotWrite(operation: "delete")` — **Passed**, 00:00:00.0106736.

**Доказательства:** [скриншот модуля](evidence/screenshots/decks.png), [HTML-отчёт](evidence/report/decks.html), [TRX](evidence/tests.trx).

<a id="tc-16"></a>
## TC-16 — Перенос между своими колодами и каскадное удаление

- **Приоритет:** H. **Требования:** FR-08, FR-09, FR-18, FR-20, FR-21.
- **Модуль/подмодуль:** Колоды / Scenario.
- **Исходные данные:** Две колоды A; одна повторённая карточка с журналом
- **Исполнение:** `CardCrud_MoveBetweenOwnDecks_DeleteDeckCascadesCardAndReviewLog`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiScenarios.cs).

**Шаги:**

1. Создать карточку и выполнить Easy.
2. Изменить слово/перевод и DeckId на свою вторую колоду.
3. Сравнить расписание до/после; прочитать списки и статистику.
4. Удалить вторую колоду; проверить GET карточки и журнал БД.

**Ожидаемый результат:** PUT=204; содержимое и DeckId изменены, State/Due сохранены; счётчики корректны; DELETE=204; карточка=404 и журнал удалён.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiScenarios.CardCrud_MoveBetweenOwnDecks_DeleteDeckCascadesCardAndReviewLog` — **Passed**, 00:00:05.0928862.

**Доказательства:** [скриншот модуля](evidence/screenshots/decks.png), [HTML-отчёт](evidence/report/decks.html), [TRX](evidence/tests.trx).

<a id="tc-17"></a>
## TC-17 — Границы Title при создании текста

- **Приоритет:** M. **Требования:** FR-10.
- **Модуль/подмодуль:** Тексты и импорт / Integration.
- **Исходные данные:** Title длиной 0 / 1 / 100 / 101; Text=Hello world!; Language=1
- **Исполнение:** `Text_TitleLength_ValidatesBothBoundaries`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Войти.
2. Для каждой длины POST multipart /api/v1/texts.
3. Проверить статус и число Texts в БД.

**Ожидаемый результат:** 0/101 →400 и нет записи; 1/100 →201 и одна запись.

**Статус:** Passed; вариантов: 4. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.Text_TitleLength_ValidatesBothBoundaries(length: 101, status: 400)` — **Passed**, 00:00:01.1717636.
- `Wordition.Tests.Integration.ApiIntegrationTests.Text_TitleLength_ValidatesBothBoundaries(length: 1, status: 201)` — **Passed**, 00:00:06.2735333.
- `Wordition.Tests.Integration.ApiIntegrationTests.Text_TitleLength_ValidatesBothBoundaries(length: 100, status: 201)` — **Passed**, 00:00:01.2638202.
- `Wordition.Tests.Integration.ApiIntegrationTests.Text_TitleLength_ValidatesBothBoundaries(length: 0, status: 400)` — **Passed**, 00:00:05.4917894.

**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-18"></a>
## TC-18 — TXT в UTF-8 имеет приоритет над Text

- **Приоритет:** M. **Требования:** FR-11.
- **Модуль/подмодуль:** Тексты и импорт / Integration.
- **Исходные данные:** File=reading.TXT с Hello мир!; поле Text=ignored
- **Исполнение:** `UploadTxt_FileOverridesTextAndPreservesUtf8`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Войти и отправить форму с File и Text.
2. GET созданного текста; объединить Content токенов.

**Ожидаемый результат:** 201; прочитано Hello мир!, а не ignored; кириллица сохранена.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.UploadTxt_FileOverridesTextAndPreservesUtf8` — **Passed**, 00:00:01.6088639.

**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-19"></a>
## TC-19 — Извлечение текста из корректного DOCX

- **Приоритет:** M. **Требования:** FR-11.
- **Модуль/подмодуль:** Тексты и импорт / Unit.
- **Исходные данные:** В памяти ZIP/DOCX с абзацем Hello world!
- **Исполнение:** `DocxReader_ValidDocument_ExtractsParagraphText`; [исходный файл](../../tests/Wordition.Tests/Unit/KnownTokenizerDefects.cs).

**Шаги:**

1. Создать минимальный корректный DOCX.
2. Передать поток DocxReaderStrategy.ReadFile.
3. Сравнить извлечённую строку.

**Ожидаемый результат:** Результат содержит Hello world!; это модульная проверка ридера, не HTTP-загрузка.

**Статус:** Failed; вариантов: 1. Дефект: [DEF-01](defects.md#def-01).

**Фактический результат:**

- `Wordition.Tests.Unit.KnownTokenizerDefects.DocxReader_ValidDocument_ExtractsParagraphText` — **Failed**, 00:00:00.0189667.

```text
Assert.Contains() Failure: Sub-string not found
String:    ""
Not found: "Hello world!"
```


**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-20"></a>
## TC-20 — Недопустимое расширение файла

- **Приоритет:** H. **Требования:** FR-12, FR-27.
- **Модуль/подмодуль:** Тексты и импорт / Integration.
- **Исходные данные:** bad.pdf / noextension; байты 01 02 03
- **Исполнение:** `Text_InvalidFileExtension_Return400`; [исходный файл](../../tests/Wordition.Tests/Integration/KnownApiDefects.cs).

**Шаги:**

1. Войти.
2. POST multipart /api/v1/texts с файлом каждого типа.

**Ожидаемый результат:** 400 для обоих файлов.

**Статус:** Failed; вариантов: 2. Дефект: [DEF-06](defects.md#def-06).

**Фактический результат:**

- `Wordition.Tests.Integration.KnownApiDefects.Text_InvalidFileExtension_Return400(filename: "noextension")` — **Failed**, 00:00:01.1618275.

```text
Assert.Equal() Failure: Values differ
Expected: BadRequest
Actual:   InternalServerError
```

- `Wordition.Tests.Integration.KnownApiDefects.Text_InvalidFileExtension_Return400(filename: "bad.pdf")` — **Failed**, 00:00:03.8756002.

```text
Assert.Equal() Failure: Values differ
Expected: BadRequest
Actual:   InternalServerError
```


**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-21"></a>
## TC-21 — Лимит текста, извлечённого из TXT

- **Приоритет:** M. **Требования:** FR-12.
- **Модуль/подмодуль:** Тексты и импорт / Integration.
- **Исходные данные:** large.txt: 1 000 001 символ a
- **Исполнение:** `Text_ImportedContentAboveLimit_Return400WithoutSaving`; [исходный файл](../../tests/Wordition.Tests/Integration/Lab3AcceptanceTests.cs).

**Шаги:**

1. Войти.
2. Загрузить large.txt через POST /api/v1/texts.
3. Проверить статус; при успешном отказе проверить отсутствие записи.

**Ожидаемый результат:** 400 и отсутствие созданного Text.

**Статус:** Failed; вариантов: 1. Дефект: [DEF-06](defects.md#def-06).

**Фактический результат:**

- `Wordition.Tests.Integration.Lab3AcceptanceTests.Text_ImportedContentAboveLimit_Return400WithoutSaving` — **Failed**, 00:00:06.6159915.

```text
Assert.Equal() Failure: Values differ
Expected: BadRequest
Actual:   Created
```


**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-22"></a>
## TC-22 — Токены поддерживаемого текста и смещения

- **Приоритет:** M. **Требования:** FR-13.
- **Модуль/подмодуль:** Тексты и импорт / Unit.
- **Исходные данные:** Пустая строка; Hello world!; 123 45; CRLF
- **Исполнение:** `Tokenizer_SupportedInput_PreservesContentOffsetsAndTypes`; [исходный файл](../../tests/Wordition.Tests/Unit/TokenFileAndErrorTests.cs).

**Шаги:**

1. Вызвать TextTokenizer.Tokenize для каждого входа.
2. Соединить Content и проверить Position/типы.

**Ожидаемый результат:** Исходная строка восстановлена точно; смещения указывают на соответствующие фрагменты.

**Статус:** Passed; вариантов: 4. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TokenFileAndErrorTests.Tokenizer_SupportedInput_PreservesContentOffsetsAndTypes(text: "Hello world!", count: 4)` — **Passed**, 00:00:00.0651507.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.Tokenizer_SupportedInput_PreservesContentOffsetsAndTypes(text: "", count: 0)` — **Passed**, 00:00:00.0044071.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.Tokenizer_SupportedInput_PreservesContentOffsetsAndTypes(text: "\r\n", count: 1)` — **Passed**, 00:00:00.0001113.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.Tokenizer_SupportedInput_PreservesContentOffsetsAndTypes(text: "123 45", count: 3)` — **Passed**, 00:00:00.0020966.

**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-23"></a>
## TC-23 — Одиночные буквы и сложная пунктуация без потерь

- **Приоритет:** M. **Требования:** FR-13.
- **Модуль/подмодуль:** Тексты и импорт / Unit.
- **Исходные данные:** I; a; Hello: (world);; I am a student: (hello); can't!
- **Исполнение:** `Tokenizer_AnySupportedReadingText_MustNotLoseCharacters`; [исходный файл](../../tests/Wordition.Tests/Unit/KnownTokenizerDefects.cs).

**Шаги:**

1. Передать каждую строку в TextTokenizer.Tokenize.
2. Соединить токены без добавления символов.
3. Сравнить с исходной строкой.

**Ожидаемый результат:** Все символы исходного текста сохранены.

**Статус:** Failed; вариантов: 4. Дефект: [DEF-02](defects.md#def-02).

**Фактический результат:**

- `Wordition.Tests.Unit.KnownTokenizerDefects.Tokenizer_AnySupportedReadingText_MustNotLoseCharacters(text: "I")` — **Failed**, 00:00:00.0002348.

```text
Assert.Equal() Failure: Strings differ
           ↓ (pos 0)
Expected: "I"
Actual:   ""
```

- `Wordition.Tests.Unit.KnownTokenizerDefects.Tokenizer_AnySupportedReadingText_MustNotLoseCharacters(text: "a")` — **Failed**, 00:00:00.0009250.

```text
Assert.Equal() Failure: Strings differ
           ↓ (pos 0)
Expected: "a"
Actual:   ""
```

- `Wordition.Tests.Unit.KnownTokenizerDefects.Tokenizer_AnySupportedReadingText_MustNotLoseCharacters(text: "I am a student: (hello); can't!")` — **Failed**, 00:00:00.0462876.

```text
Assert.Equal() Failure: Strings differ
           ↓ (pos 0)
Expected: "I am a student: (hello); can't!"
Actual:   " am  student hello can!"
           ↑ (pos 0)
```

- `Wordition.Tests.Unit.KnownTokenizerDefects.Tokenizer_AnySupportedReadingText_MustNotLoseCharacters(text: "Hello: (world);")` — **Failed**, 00:00:00.0004215.

```text
Assert.Equal() Failure: Strings differ
                ↓ (pos 5)
Expected: "Hello: (world);"
Actual:   "Hello world"
                ↑ (pos 5)
```


**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-24"></a>
## TC-24 — Создание → изменение → список → удаление текста

- **Приоритет:** H. **Требования:** FR-10, FR-13, FR-14, FR-15.
- **Модуль/подмодуль:** Тексты и импорт / Scenario.
- **Исходные данные:** Reading / Hello world!; затем Updated / Hello again!
- **Исполнение:** `TextCrud_CreateEditReadDelete_PreservesCreationDateAndEndsIn404`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiScenarios.cs).

**Шаги:**

1. POST multipart нового текста.
2. PUT формы с новым заглавием и содержимым.
3. GET текста и списка; сравнить CreatedAt.
4. DELETE и повторный GET.

**Ожидаемый результат:** Создание=201, изменение=200; новое содержимое и прежний CreatedAt; один объект в списке; DELETE=200, затем GET=404.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiScenarios.TextCrud_CreateEditReadDelete_PreservesCreationDateAndEndsIn404` — **Passed**, 00:00:07.1078758.

**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-25"></a>
## TC-25 — Обработчики текстов сохраняют владельца и CreatedAt

- **Приоритет:** H. **Требования:** FR-14, FR-15.
- **Модуль/подмодуль:** Тексты и импорт / Unit.
- **Исходные данные:** Моки; текст с CreatedAt двухдневной давности
- **Исполнение:** `TextOperations_WithMockRepository_KeepOwnerAndCreationDate`; [исходный файл](../../tests/Wordition.Tests/Unit/TextAndCardTests.cs).

**Шаги:**

1. Вызвать создание, список, чтение, изменение и удаление через обработчики.
2. Проверить переданную на обновление сущность и число сохранений.

**Ожидаемый результат:** UserId, Id и CreatedAt сохраняются; удаляется заданный GUID; SaveAsync вызван три раза.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TextAndCardTests.TextOperations_WithMockRepository_KeepOwnerAndCreationDate` — **Passed**, 00:00:00.5504868.

**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-26"></a>
## TC-26 — Несуществующий текст: чтение, изменение, удаление

- **Приоритет:** H. **Требования:** FR-15, FR-27.
- **Модуль/подмодуль:** Тексты и импорт / Unit.
- **Исходные данные:** Моки; неизвестный GUID; get / update / delete
- **Исполнение:** `TextOperations_MissingText_ThrowWithoutSaving`; [исходный файл](../../tests/Wordition.Tests/Unit/TextAndCardTests.cs).

**Шаги:**

1. Настроить отсутствие текста.
2. Вызвать каждую операцию.
3. Проверить исключение и SaveAsync.

**Ожидаемый результат:** NotFoundException с GUID; сохранений нет.

**Статус:** Passed; вариантов: 3. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TextAndCardTests.TextOperations_MissingText_ThrowWithoutSaving(operation: "get")` — **Passed**, 00:00:00.0198927.
- `Wordition.Tests.Unit.TextAndCardTests.TextOperations_MissingText_ThrowWithoutSaving(operation: "delete")` — **Passed**, 00:00:00.0050063.
- `Wordition.Tests.Unit.TextAndCardTests.TextOperations_MissingText_ThrowWithoutSaving(operation: "update")` — **Passed**, 00:00:00.0061243.

**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-27"></a>
## TC-27 — Создание карточки в отсутствующей колоде

- **Приоритет:** H. **Требования:** FR-16, FR-27.
- **Модуль/подмодуль:** Карточки и повторения / Integration.
- **Исходные данные:** Новый случайный DeckId
- **Исполнение:** `CreateCard_MissingDeck_Return404WithoutInsertingWords`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Войти.
2. POST /api/v1/cards с неизвестным DeckId.
3. Проверить Cards и Words в БД.

**Ожидаемый результат:** 404; Cards и Words пустые.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.CreateCard_MissingDeck_Return404WithoutInsertingWords` — **Passed**, 00:00:01.4604672.

**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-28"></a>
## TC-28 — Создание карточки в чужой колоде

- **Приоритет:** H. **Требования:** FR-16, NFR-01.
- **Модуль/подмодуль:** Карточки и повторения / Integration.
- **Исходные данные:** Пользователи A/B; колода B
- **Исполнение:** `Card_CreateInForeignDeck_Return404WithoutInserting`; [исходный файл](../../tests/Wordition.Tests/Integration/Lab3AcceptanceTests.cs).

**Шаги:**

1. Войти A и B отдельными клиентами.
2. Клиентом A создать карточку с DeckId пользователя B.
3. Проверить Cards в БД.

**Ожидаемый результат:** 404; карточка не создана.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.Lab3AcceptanceTests.Card_CreateInForeignDeck_Return404WithoutInserting` — **Passed**, 00:00:06.9061130.

**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-29"></a>
## TC-29 — Начальное состояние и списки двух колод

- **Приоритет:** H. **Требования:** FR-16, FR-17, FR-18.
- **Модуль/подмодуль:** Карточки и повторения / Integration.
- **Исходные данные:** Две свои колоды; карточка hello / привет в каждой
- **Исполнение:** `Card_NewCardAndTwoDeckLists_PreserveInitialFieldsAndScope`; [исходный файл](../../tests/Wordition.Tests/Integration/Lab3AcceptanceTests.cs).

**Шаги:**

1. Создать первую карточку между отметками времени before/after.
2. Создать вторую карточку в другой колоде.
3. GET первой, всех карточек и карточек первой колоды.

**Ожидаемый результат:** Learning, LastReviewedAt=null; Due в окне before−5s..after+5s; четыре неотрицательных интервала; слово и перевод совпадают; общий список содержит две, выбранная колода одну карточку.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.Lab3AcceptanceTests.Card_NewCardAndTwoDeckLists_PreserveInitialFieldsAndScope` — **Passed**, 00:00:09.0219262.

**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-30"></a>
## TC-30 — Чужую карточку нельзя читать, менять, удалять или повторять

- **Приоритет:** H. **Требования:** FR-18, FR-20, FR-21, FR-23, NFR-01.
- **Модуль/подмодуль:** Карточки и повторения / Integration.
- **Исходные данные:** Карточка A; клиент B; get/edit/delete/review
- **Исполнение:** `Card_ForeignUser_CannotAccessOrMutate`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Создать карточку A.
2. Клиентом B выполнить каждую операцию по GUID карточки A.
3. Проверить карточку A, журнал и общий список B.

**Ожидаемый результат:** Все операции дают 404; карточка A сохранена; чужой журнал не появляется, список B пуст.

**Статус:** Passed; вариантов: 4. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.Card_ForeignUser_CannotAccessOrMutate(operation: "review")` — **Passed**, 00:00:07.7869892.
- `Wordition.Tests.Integration.ApiIntegrationTests.Card_ForeignUser_CannotAccessOrMutate(operation: "delete")` — **Passed**, 00:00:08.3354731.
- `Wordition.Tests.Integration.ApiIntegrationTests.Card_ForeignUser_CannotAccessOrMutate(operation: "edit")` — **Passed**, 00:00:13.0142325.
- `Wordition.Tests.Integration.ApiIntegrationTests.Card_ForeignUser_CannotAccessOrMutate(operation: "get")` — **Passed**, 00:00:09.2395955.

**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-31"></a>
## TC-31 — Длина слова и перевода за пределами БД

- **Приоритет:** H. **Требования:** FR-16, FR-27.
- **Модуль/подмодуль:** Карточки и повторения / Integration.
- **Исходные данные:** Word: 21 символ / Translation: 31 символ
- **Исполнение:** `Card_FieldExceedingDatabaseLimit_Return400InsteadOf500`; [исходный файл](../../tests/Wordition.Tests/Integration/KnownApiDefects.cs).

**Шаги:**

1. Войти и создать свою колоду.
2. POST /api/v1/cards с каждым превышением.

**Ожидаемый результат:** 400 до сохранения, а не внутренняя ошибка.

**Статус:** Failed; вариантов: 2. Дефект: [DEF-06](defects.md#def-06).

**Фактический результат:**

- `Wordition.Tests.Integration.KnownApiDefects.Card_FieldExceedingDatabaseLimit_Return400InsteadOf500(field: "translation")` — **Failed**, 00:00:06.7047573.

```text
Assert.Equal() Failure: Values differ
Expected: BadRequest
Actual:   InternalServerError
```

- `Wordition.Tests.Integration.KnownApiDefects.Card_FieldExceedingDatabaseLimit_Return400InsteadOf500(field: "word")` — **Failed**, 00:00:06.9862228.

```text
Assert.Equal() Failure: Values differ
Expected: BadRequest
Actual:   InternalServerError
```


**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-32"></a>
## TC-32 — Перенос своей карточки в чужую колоду запрещён

- **Приоритет:** H. **Требования:** FR-20, NFR-01.
- **Модуль/подмодуль:** Карточки и повторения / Integration.
- **Исходные данные:** Карточка A; целевая колода B
- **Исполнение:** `Card_MoveToForeignDeck_Return404AndPreserveOwnerCollection`; [исходный файл](../../tests/Wordition.Tests/Integration/KnownApiDefects.cs).

**Шаги:**

1. Создать карточку A и колоду B.
2. Клиентом A выполнить PUT карточки с DeckId B.
3. При отказе перечитать исходную карточку.

**Ожидаемый результат:** 404; исходная колода карточки сохранена.

**Статус:** Failed; вариантов: 1. Дефект: [DEF-03](defects.md#def-03).

**Фактический результат:**

- `Wordition.Tests.Integration.KnownApiDefects.Card_MoveToForeignDeck_Return404AndPreserveOwnerCollection` — **Failed**, 00:00:05.8597241.

```text
Assert.Equal() Failure: Values differ
Expected: NotFound
Actual:   NoContent
```


**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-33"></a>
## TC-33 — Окно Due и выбранная колода

- **Приоритет:** H. **Требования:** FR-19.
- **Модуль/подмодуль:** Карточки и повторения / Integration.
- **Исходные данные:** Due=now−1 / now+19 / now+21 минут; другая колода с карточкой
- **Исполнение:** `DueCards_DueTime_FiltersWindowAndDeck`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Создать две колоды и подготовить Due тестовой карточки через БД.
2. GET /api/v1/decks/{first}/cards/due.
3. Проверить наличие тестовой карточки и DeckId результатов.

**Ожидаемый результат:** −1 и +19 включены; +21 исключена; карточек другой колоды нет. Точная граница +20 этим кейсом не измеряется.

**Статус:** Passed; вариантов: 3. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.DueCards_DueTime_FiltersWindowAndDeck(minutes: 21, expected: False)` — **Passed**, 00:00:07.7508079.
- `Wordition.Tests.Integration.ApiIntegrationTests.DueCards_DueTime_FiltersWindowAndDeck(minutes: 19, expected: True)` — **Passed**, 00:00:07.7781904.
- `Wordition.Tests.Integration.ApiIntegrationTests.DueCards_DueTime_FiltersWindowAndDeck(minutes: -1, expected: True)` — **Passed**, 00:00:07.5470736.

**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-34"></a>
## TC-34 — Обработчик review сохраняет результат планировщика и один журнал

- **Приоритет:** H. **Требования:** FR-16, FR-18, FR-20, FR-23, FR-24.
- **Модуль/подмодуль:** Карточки и повторения / Unit.
- **Исходные данные:** Моки репозиториев и IScheduler; детерминированный Review
- **Исполнение:** `CardOperations_MockedScheduler_PersistsMappedReviewAndOneLog`; [исходный файл](../../tests/Wordition.Tests/Unit/TextAndCardTests.cs).

**Шаги:**

1. Выполнить операции карточки через обработчики.
2. Вызвать review с Good и duration=100.
3. Проверить маппинг, журнал и сохранения.

**Ожидаемый результат:** Результат State=Review, Stability=3, Difficulty=4; один журнал с правильными Rating/duration; сохранения соответствуют операциям.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TextAndCardTests.CardOperations_MockedScheduler_PersistsMappedReviewAndOneLog` — **Passed**, 00:00:00.1227966.

**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-35"></a>
## TC-35 — Отсутствующая карточка не вызывает планировщик

- **Приоритет:** H. **Требования:** FR-18, FR-20, FR-21, FR-23, FR-27.
- **Модуль/подмодуль:** Карточки и повторения / Unit.
- **Исходные данные:** Моки; get / update / delete / review; неизвестный GUID
- **Исполнение:** `CardOperations_MissingCard_DoNotCallSchedulerOrSave`; [исходный файл](../../tests/Wordition.Tests/Unit/TextAndCardTests.cs).

**Шаги:**

1. Настроить GetCardAsync=null.
2. Вызвать каждую операцию.
3. Проверить исключение, планировщик и SaveAsync.

**Ожидаемый результат:** NotFoundException; планировщик и сохранение не вызываются.

**Статус:** Passed; вариантов: 4. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TextAndCardTests.CardOperations_MissingCard_DoNotCallSchedulerOrSave(operation: "delete")` — **Passed**, 00:00:00.0265441.
- `Wordition.Tests.Unit.TextAndCardTests.CardOperations_MissingCard_DoNotCallSchedulerOrSave(operation: "get")` — **Passed**, 00:00:00.0099351.
- `Wordition.Tests.Unit.TextAndCardTests.CardOperations_MissingCard_DoNotCallSchedulerOrSave(operation: "update")` — **Passed**, 00:00:00.0178498.
- `Wordition.Tests.Unit.TextAndCardTests.CardOperations_MissingCard_DoNotCallSchedulerOrSave(operation: "review")` — **Passed**, 00:00:00.0148985.

**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-36"></a>
## TC-36 — Четыре допустимых оценки и нулевая длительность

- **Приоритет:** H. **Требования:** FR-22, FR-23, FR-24.
- **Модуль/подмодуль:** Карточки и повторения / Scenario.
- **Исходные данные:** Новая карточка; rating=1/2/3/4, reviewDuration=0
- **Исполнение:** `Review_NewCard_UsesAllFourValidRatings`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiScenarios.cs).

**Шаги:**

1. Для каждой оценки создать новую карточку.
2. PUT /api/v1/cards/{id}/review.
3. Проверить ответ, State и число журналов.

**Ожидаемый результат:** 200; 1/2/3 сохраняют Learning, 4 переводит в Review; ровно один журнал на review.

**Статус:** Passed; вариантов: 4. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiScenarios.Review_NewCard_UsesAllFourValidRatings(rating: 1, expected: Learning)` — **Passed**, 00:00:02.6469014.
- `Wordition.Tests.Integration.ApiScenarios.Review_NewCard_UsesAllFourValidRatings(rating: 2, expected: Learning)` — **Passed**, 00:00:02.6775121.
- `Wordition.Tests.Integration.ApiScenarios.Review_NewCard_UsesAllFourValidRatings(rating: 4, expected: Review)` — **Passed**, 00:00:07.0119938.
- `Wordition.Tests.Integration.ApiScenarios.Review_NewCard_UsesAllFourValidRatings(rating: 3, expected: Learning)` — **Passed**, 00:00:02.7104038.

**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-37"></a>
## TC-37 — Петли Review/Relearning и возврат в Review

- **Приоритет:** H. **Требования:** FR-23, FR-24.
- **Модуль/подмодуль:** Карточки и повторения / Scenario.
- **Исходные данные:** Review + Hard/Good/Easy; Relearning + Again/Hard/Good/Easy
- **Исполнение:** `Review_ExistingState_TransitionsAccordingToLifecycle`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiScenarios.cs).

**Шаги:**

1. Достичь исходного состояния HTTP-оценками.
2. Выполнить очередной review.
3. Сравнить State с таблицей жизненного цикла и прирост журнала.

**Ожидаемый результат:** Review сохраняется; Relearning остаётся при Again/Hard, переходит в Review при Good/Easy; журнал +1.

**Статус:** Passed; вариантов: 7. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiScenarios.Review_ExistingState_TransitionsAccordingToLifecycle(initial: Relearning, rating: Good, expected: Review)` — **Passed**, 00:00:08.3079825.
- `Wordition.Tests.Integration.ApiScenarios.Review_ExistingState_TransitionsAccordingToLifecycle(initial: Review, rating: Easy, expected: Review)` — **Passed**, 00:00:07.9529987.
- `Wordition.Tests.Integration.ApiScenarios.Review_ExistingState_TransitionsAccordingToLifecycle(initial: Relearning, rating: Easy, expected: Review)` — **Passed**, 00:00:07.4063611.
- `Wordition.Tests.Integration.ApiScenarios.Review_ExistingState_TransitionsAccordingToLifecycle(initial: Relearning, rating: Hard, expected: Relearning)` — **Passed**, 00:00:09.5247624.
- `Wordition.Tests.Integration.ApiScenarios.Review_ExistingState_TransitionsAccordingToLifecycle(initial: Relearning, rating: Again, expected: Relearning)` — **Passed**, 00:00:08.0305201.
- `Wordition.Tests.Integration.ApiScenarios.Review_ExistingState_TransitionsAccordingToLifecycle(initial: Review, rating: Hard, expected: Review)` — **Passed**, 00:00:08.0032478.
- `Wordition.Tests.Integration.ApiScenarios.Review_ExistingState_TransitionsAccordingToLifecycle(initial: Review, rating: Good, expected: Review)` — **Passed**, 00:00:08.0026341.

**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-38"></a>
## TC-38 — Полный цикл Good → Good → Again → Good

- **Приоритет:** H. **Требования:** FR-17, FR-23, FR-24.
- **Модуль/подмодуль:** Карточки и повторения / Scenario.
- **Исходные данные:** Новая карточка; длительности 100,101,102,103
- **Исполнение:** `CardLifecycle_GoodGoodAgainGood_TransitionsAndPersistsOneLogPerReview`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiScenarios.cs).

**Шаги:**

1. Проверить Learning и LastReviewedAt=null.
2. Последовательно выполнить четыре review.
3. После каждого сравнить HTTP/БД, дату Due, параметры памяти и журнал.

**Ожидаемый результат:** Learning→Learning→Review→Relearning→Review; Due после LastReviewedAt; поля сохраняются; ровно один журнал с правильными значениями на шаг.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiScenarios.CardLifecycle_GoodGoodAgainGood_TransitionsAndPersistsOneLogPerReview` — **Passed**, 00:00:06.4187540.

**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-39"></a>
## TC-39 — Удаление из каждого сохраняемого состояния

- **Приоритет:** H. **Требования:** FR-21, FR-24.
- **Модуль/подмодуль:** Карточки и повторения / Scenario.
- **Исходные данные:** State=1/2/3; карточка с журналом
- **Исполнение:** `DeleteCard_FromEveryPersistedState_ReachesTerminalAbsenceAndDeletesLogs`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiScenarios.cs).

**Шаги:**

1. Создать карточку, выполнить review и подготовить выбранный State в БД.
2. DELETE /api/v1/cards/{id}.
3. GET карточки и чтение журнала БД.

**Ожидаемый результат:** DELETE=204; GET=404; журнал удалён во всех трёх исходных состояниях.

**Статус:** Passed; вариантов: 3. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiScenarios.DeleteCard_FromEveryPersistedState_ReachesTerminalAbsenceAndDeletesLogs(state: 3)` — **Passed**, 00:00:03.3387395.
- `Wordition.Tests.Integration.ApiScenarios.DeleteCard_FromEveryPersistedState_ReachesTerminalAbsenceAndDeletesLogs(state: 1)` — **Passed**, 00:00:08.0545732.
- `Wordition.Tests.Integration.ApiScenarios.DeleteCard_FromEveryPersistedState_ReachesTerminalAbsenceAndDeletesLogs(state: 2)` — **Passed**, 00:00:08.6281773.

**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-40"></a>
## TC-40 — Неверная оценка и отрицательная длительность

- **Приоритет:** H. **Требования:** FR-22, FR-24, FR-27.
- **Модуль/подмодуль:** Карточки и повторения / Integration.
- **Исходные данные:** rating=99,duration=100; rating=0,duration=100; rating=3,duration=−1
- **Исполнение:** `Review_InvalidInput_Return400WithoutChangingCardOrJournal`; [исходный файл](../../tests/Wordition.Tests/Integration/KnownApiDefects.cs).

**Шаги:**

1. Создать Learning-карточку.
2. Отправить каждый невалидный review в изолированном тесте.
3. Проверить отказ, исходное состояние и пустой журнал.

**Ожидаемый результат:** 400; карточка/журнал не изменены.

**Статус:** Failed; вариантов: 3. Дефект: [DEF-04](defects.md#def-04).

**Фактический результат:**

- `Wordition.Tests.Integration.KnownApiDefects.Review_InvalidInput_Return400WithoutChangingCardOrJournal(rating: 99, duration: 100)` — **Failed**, 00:00:02.3027278.

```text
Assert.Equal() Failure: Values differ
Expected: BadRequest
Actual:   InternalServerError
```

- `Wordition.Tests.Integration.KnownApiDefects.Review_InvalidInput_Return400WithoutChangingCardOrJournal(rating: 3, duration: -1)` — **Failed**, 00:00:07.1684907.

```text
Assert.Equal() Failure: Values differ
Expected: BadRequest
Actual:   OK
```

- `Wordition.Tests.Integration.KnownApiDefects.Review_InvalidInput_Return400WithoutChangingCardOrJournal(rating: 0, duration: 100)` — **Failed**, 00:00:01.5460067.

```text
Assert.Equal() Failure: Values differ
Expected: BadRequest
Actual:   InternalServerError
```


**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-41"></a>
## TC-41 — Атомарность расписания и журнала при сбое INSERT

- **Приоритет:** H. **Требования:** FR-24, NFR-05.
- **Модуль/подмодуль:** Карточки и повторения / Integration.
- **Исходные данные:** Learning-карточка; тестовый PostgreSQL-триггер отклоняет INSERT в CardReviewLogs
- **Исполнение:** `Review_JournalInsertFails_RollsBackScheduleAndState`; [исходный файл](../../tests/Wordition.Tests/Integration/KnownApiDefects.cs).

**Шаги:**

1. Создать триггер только в временной БД.
2. Отправить Easy-review.
3. Новым DbContext прочитать карточку и журнал.

**Ожидаемый результат:** 500 с безопасной ошибкой; State остаётся Learning, LastReviewedAt=null, журнал пуст: расписание откатилось вместе с журналом.

**Статус:** Failed; вариантов: 1. Дефект: [DEF-12](defects.md#def-12).

**Фактический результат:**

- `Wordition.Tests.Integration.KnownApiDefects.Review_JournalInsertFails_RollsBackScheduleAndState` — **Failed**, 00:00:06.7909663.

```text
Assert.Equal() Failure: Values differ
Expected: Learning
Actual:   Review
```


**Доказательства:** [скриншот модуля](evidence/screenshots/cards.png), [HTML-отчёт](evidence/report/cards.html), [TRX](evidence/tests.trx).

<a id="tc-42"></a>
## TC-42 — Перевод ru↔en через HTTP-заглушку

- **Приоритет:** M. **Требования:** FR-25.
- **Модуль/подмодуль:** Перевод / Integration.
- **Исходные данные:** hello; OriginalLanguage/TargetLanguage=0/1 и 1/0; responseStatus=200
- **Исполнение:** `Translation_HttpTransportStub_ReceivesLanguagePairAndReturnsParsedTranslation`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Войти и задать JSON ответа HttpMessageHandler.
2. GET /api/v1/translation.
3. Проверить перевод, URI, langpair и число запросов.

**Ожидаемый результат:** 200; перевод test translation; пары ru|en и en|ru; ровно один запрос к translation.invalid.

**Статус:** Passed; вариантов: 2. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.Translation_HttpTransportStub_ReceivesLanguagePairAndReturnsParsedTranslation(from: 0, to: 1, pair: "ru|en")` — **Passed**, 00:00:01.1839503.
- `Wordition.Tests.Integration.ApiIntegrationTests.Translation_HttpTransportStub_ReceivesLanguagePairAndReturnsParsedTranslation(from: 1, to: 0, pair: "en|ru")` — **Passed**, 00:00:01.0059404.

**Доказательства:** [скриншот модуля](evidence/screenshots/translation.png), [HTML-отчёт](evidence/report/translation.html), [TRX](evidence/tests.trx).

<a id="tc-43"></a>
## TC-43 — JSON null провайдера даёт безопасный 502

- **Приоритет:** H. **Требования:** FR-26, FR-27.
- **Модуль/подмодуль:** Перевод / Integration.
- **Исходные данные:** MyMemory-заглушка возвращает JSON null
- **Исполнение:** `Translation_JsonNull_MapsDomainExceptionTo502`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Войти; установить External.Body=null как JSON-строку.
2. Вызвать Translation и прочитать безопасное тело.

**Ожидаемый результат:** 502; тело не содержит Exception.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.Translation_JsonNull_MapsDomainExceptionTo502` — **Passed**, 00:00:01.0256543.

**Доказательства:** [скриншот модуля](evidence/screenshots/translation.png), [HTML-отчёт](evidence/report/translation.html), [TRX](evidence/tests.trx).

<a id="tc-44"></a>
## TC-44 — HTTP 500, таймаут и повреждённый ответ провайдера

- **Приоритет:** H. **Требования:** FR-26, FR-27.
- **Модуль/подмодуль:** Перевод / Integration.
- **Исходные данные:** server / timeout / json / missing-data
- **Исполнение:** `Translation_ProviderFailure_Return502`; [исходный файл](../../tests/Wordition.Tests/Integration/KnownApiDefects.cs).

**Шаги:**

1. Для каждого режима настроить HTTP-заглушку.
2. Вызвать GET Translation.
3. Проверить HTTP-статус API.

**Ожидаемый результат:** Каждый сбой провайдера нормализован в 502.

**Статус:** Failed; вариантов: 4. Дефект: [DEF-07](defects.md#def-07).

**Фактический результат:**

- `Wordition.Tests.Integration.KnownApiDefects.Translation_ProviderFailure_Return502(failure: "json")` — **Failed**, 00:00:05.3804844.

```text
Assert.Equal() Failure: Values differ
Expected: BadGateway
Actual:   InternalServerError
```

- `Wordition.Tests.Integration.KnownApiDefects.Translation_ProviderFailure_Return502(failure: "missing-data")` — **Failed**, 00:00:05.7906990.

```text
Assert.Equal() Failure: Values differ
Expected: BadGateway
Actual:   InternalServerError
```

- `Wordition.Tests.Integration.KnownApiDefects.Translation_ProviderFailure_Return502(failure: "timeout")` — **Failed**, 00:00:01.1832048.

```text
Assert.Equal() Failure: Values differ
Expected: BadGateway
Actual:   InternalServerError
```

- `Wordition.Tests.Integration.KnownApiDefects.Translation_ProviderFailure_Return502(failure: "server")` — **Failed**, 00:00:03.6550157.

```text
Assert.Equal() Failure: Values differ
Expected: BadGateway
Actual:   InternalServerError
```


**Доказательства:** [скриншот модуля](evidence/screenshots/translation.png), [HTML-отчёт](evidence/report/translation.html), [TRX](evidence/tests.trx).

<a id="tc-45"></a>
## TC-45 — Слово передаётся одним параметром q

- **Приоритет:** M. **Требования:** FR-25.
- **Модуль/подмодуль:** Перевод / Integration.
- **Исходные данные:** a&b / C++ / #tag
- **Исполнение:** `Translation_SpecialCharacters_ArePreservedAsOneQueryParameter`; [исходный файл](../../tests/Wordition.Tests/Integration/KnownApiDefects.cs).

**Шаги:**

1. Отправить корректно закодированный Word в API.
2. Перехватить исходящий URI в HttpMessageHandler.
3. Разобрать query через QueryHelpers.ParseQuery.

**Ожидаемый результат:** API=200; q равен исходной строке; ровно два параметра q и langpair.

**Статус:** Failed; вариантов: 3. Дефект: [DEF-08](defects.md#def-08).

**Фактический результат:**

- `Wordition.Tests.Integration.KnownApiDefects.Translation_SpecialCharacters_ArePreservedAsOneQueryParameter(word: "C++")` — **Failed**, 00:00:00.8831986.

```text
Assert.Equal() Failure: Strings differ
            ↓ (pos 1)
Expected: "C++"
Actual:   "C  "
            ↑ (pos 1)
```

- `Wordition.Tests.Integration.KnownApiDefects.Translation_SpecialCharacters_ArePreservedAsOneQueryParameter(word: "#tag")` — **Failed**, 00:00:01.0631584.

```text
Assert.Equal() Failure: Strings differ
           ↓ (pos 0)
Expected: "#tag"
Actual:   ""
```

- `Wordition.Tests.Integration.KnownApiDefects.Translation_SpecialCharacters_ArePreservedAsOneQueryParameter(word: "a&b")` — **Failed**, 00:00:01.4239981.

```text
Assert.Equal() Failure: Strings differ
            ↓ (pos 1)
Expected: "a&b"
Actual:   "a"
```


**Доказательства:** [скриншот модуля](evidence/screenshots/translation.png), [HTML-отчёт](evidence/report/translation.html), [TRX](evidence/tests.trx).

<a id="tc-46"></a>
## TC-46 — Безопасный структурированный ответ обработчиков ошибок

- **Приоритет:** H. **Требования:** FR-27.
- **Модуль/подмодуль:** Обработка ошибок / Unit.
- **Исходные данные:** NotFound, NotUniqueLogin, Forbidden, BadGateway, общий Exception
- **Исполнение:** `ExceptionHandlers_MatchingException_WriteSafeStructuredResponse`; [исходный файл](../../tests/Wordition.Tests/Unit/TokenFileAndErrorTests.cs).

**Шаги:**

1. Передать исключение соответствующему обработчику с HttpContext.
2. Прочитать JSON и HTTP-статус.

**Ожидаемый результат:** Соответствующие 404/409/403/502/500; message/statusCode/traceId присутствуют; внутренние детали общего исключения скрыты.

**Статус:** Passed; вариантов: 5. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TokenFileAndErrorTests.ExceptionHandlers_MatchingException_WriteSafeStructuredResponse(kind: "duplicate", status: 409)` — **Passed**, 00:00:00.0026675.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.ExceptionHandlers_MatchingException_WriteSafeStructuredResponse(kind: "global", status: 500)` — **Passed**, 00:00:00.0050635.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.ExceptionHandlers_MatchingException_WriteSafeStructuredResponse(kind: "forbidden", status: 403)` — **Passed**, 00:00:00.0025304.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.ExceptionHandlers_MatchingException_WriteSafeStructuredResponse(kind: "not-found", status: 404)` — **Passed**, 00:00:00.0041510.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.ExceptionHandlers_MatchingException_WriteSafeStructuredResponse(kind: "gateway", status: 502)` — **Passed**, 00:00:00.2148730.

**Доказательства:** [скриншот модуля](evidence/screenshots/errors.png), [HTML-отчёт](evidence/report/errors.html), [TRX](evidence/tests.trx).

<a id="tc-47"></a>
## TC-47 — Неподходящее исключение передаётся следующему обработчику

- **Приоритет:** H. **Требования:** FR-27.
- **Модуль/подмодуль:** Обработка ошибок / Unit.
- **Исходные данные:** Четыре специализированных обработчика; посторонний Exception
- **Исполнение:** `ExceptionHandlers_UnrelatedException_DelegateWithoutWriting`; [исходный файл](../../tests/Wordition.Tests/Unit/TokenFileAndErrorTests.cs).

**Шаги:**

1. Вызвать TryHandleAsync с чужим типом исключения.
2. Проверить возвращённый флаг и тело ответа.

**Ожидаемый результат:** false; обработчик не записывает ответ.

**Статус:** Passed; вариантов: 4. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TokenFileAndErrorTests.ExceptionHandlers_UnrelatedException_DelegateWithoutWriting(kind: "forbidden")` — **Passed**, 00:00:00.0128517.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.ExceptionHandlers_UnrelatedException_DelegateWithoutWriting(kind: "duplicate")` — **Passed**, 00:00:00.0001130.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.ExceptionHandlers_UnrelatedException_DelegateWithoutWriting(kind: "gateway")` — **Passed**, 00:00:00.0000719.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.ExceptionHandlers_UnrelatedException_DelegateWithoutWriting(kind: "not-found")` — **Passed**, 00:00:00.0009123.

**Доказательства:** [скриншот модуля](evidence/screenshots/errors.png), [HTML-отчёт](evidence/report/errors.html), [TRX](evidence/tests.trx).

<a id="tc-48"></a>
## TC-48 — Репозиторий пользователя и каскад refresh

- **Приоритет:** H. **Требования:** FR-01, FR-04, FR-05.
- **Модуль/подмодуль:** Данные и репозитории / Integration.
- **Исходные данные:** User repo; новый пользователь, refresh и отсутствующий GUID
- **Исполнение:** `UserRepository_CrudAndAbsentUpdates_PersistsAndCascadesTokens`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Добавить и прочитать User по login/Id.
2. Обновить существующего и отсутствующего User.
3. Добавить refresh; удалить User.
4. Проверить отсутствие User и refresh.

**Ожидаемый результат:** CRUD сохраняется; отсутствующий update не создаёт запись; удаление User удаляет refresh.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.UserRepository_CrudAndAbsentUpdates_PersistsAndCascadesTokens` — **Passed**, 00:00:01.9400977.

**Доказательства:** [скриншот модуля](evidence/screenshots/data.png), [HTML-отчёт](evidence/report/data.html), [TRX](evidence/tests.trx).

<a id="tc-49"></a>
## TC-49 — Репозитории не вставляют отсутствующие объекты; журнал фильтрует владельца

- **Приоритет:** H. **Требования:** FR-15, FR-20, FR-24.
- **Модуль/подмодуль:** Данные и репозитории / Integration.
- **Исходные данные:** Одна reviewed-карточка; чужой UserId; неизвестные GUID
- **Исполнение:** `Repositories_MissingUpdatesDoNotInsertAndReviewLogsFilterOwner`; [исходный файл](../../tests/Wordition.Tests/Integration/ApiIntegrationTests.cs).

**Шаги:**

1. Прочитать журнал своим и чужим UserId.
2. Обновить отсутствующую карточку и текст.
3. Проверить количество Cards/Texts.

**Ожидаемый результат:** Свой журнал содержит одну запись, чужой пуст; отсутствующие update не вставляют записи.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Integration.ApiIntegrationTests.Repositories_MissingUpdatesDoNotInsertAndReviewLogsFilterOwner` — **Passed**, 00:00:03.6203130.

**Доказательства:** [скриншот модуля](evidence/screenshots/data.png), [HTML-отчёт](evidence/report/data.html), [TRX](evidence/tests.trx).

<a id="tc-50"></a>
## TC-50 — Разбор расширений файлов

- **Приоритет:** M. **Требования:** FR-11, FR-12.
- **Модуль/подмодуль:** Тексты и импорт / Unit.
- **Исходные данные:** Наборы имён из InlineData: поддерживаемые расширения/без расширения
- **Исполнение:** `FileExtension_SupportedOrAbsent_IsNormalized`; [исходный файл](../../tests/Wordition.Tests/Unit/TokenFileAndErrorTests.cs).

**Шаги:**

1. Вызвать FileExtensionValidation для каждого имени.
2. Сравнить нормализованное расширение.

**Ожидаемый результат:** Поддерживаемое расширение нормализовано; отсутствие расширения возвращает пустое значение на этом уровне, HTTP-отказ проверяет TC-20.

**Статус:** Passed; вариантов: 3. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TokenFileAndErrorTests.FileExtension_SupportedOrAbsent_IsNormalized(name: "file.docx", expected: ".docx")` — **Passed**, 00:00:00.0073935.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.FileExtension_SupportedOrAbsent_IsNormalized(name: "file.TXT", expected: ".txt")` — **Passed**, 00:00:00.0000357.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.FileExtension_SupportedOrAbsent_IsNormalized(name: "noextension", expected: "")` — **Passed**, 00:00:00.0006496.

**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-51"></a>
## TC-51 — Валидатор отклоняет неподдерживаемое расширение

- **Приоритет:** M. **Требования:** FR-12.
- **Модуль/подмодуль:** Тексты и импорт / Unit.
- **Исходные данные:** file.pdf; запрос без File
- **Исполнение:** `FileExtension_Unsupported_ThrowsValidationException`; [исходный файл](../../tests/Wordition.Tests/Unit/TokenFileAndErrorTests.cs).

**Шаги:**

1. Вызвать FileExtensionValidation.GetExtension для PDF; отдельно проверить запрос без File.

**Ожидаемый результат:** Для PDF ValidationException; без File возвращается пустое расширение. HTTP-преобразование ошибки проверяется TC-20.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TokenFileAndErrorTests.FileExtension_Unsupported_ThrowsValidationException` — **Passed**, 00:00:00.0010483.

**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-52"></a>
## TC-52 — Стратегия TXT и фабрика ридеров

- **Приоритет:** M. **Требования:** FR-11.
- **Модуль/подмодуль:** Тексты и импорт / Unit.
- **Исходные данные:** UTF-8 поток с кириллицей; расширения txt/docx/неподдерживаемое
- **Исполнение:** `TxtStrategy_ReadsUtf8AndFactorySelectsReaders`; [исходный файл](../../tests/Wordition.Tests/Unit/TokenFileAndErrorTests.cs).

**Шаги:**

1. Прочитать UTF-8 поток TxtReaderStrategy.
2. Запросить у фабрики стратегии по расширениям.
3. Проверить неподдерживаемый тип.

**Ожидаемый результат:** TXT сохраняет Unicode; выбираются корректные типы стратегий; неизвестный тип отклоняется.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TokenFileAndErrorTests.TxtStrategy_ReadsUtf8AndFactorySelectsReaders` — **Passed**, 00:00:00.0092660.

**Доказательства:** [скриншот модуля](evidence/screenshots/texts.png), [HTML-отчёт](evidence/report/texts.html), [TRX](evidence/tests.trx).

<a id="tc-53"></a>
## TC-53 — Языковые коды и неизвестное значение

- **Приоритет:** M. **Требования:** FR-25.
- **Модуль/подмодуль:** Перевод / Unit.
- **Исходные данные:** Russian / English / неизвестный enum
- **Исполнение:** `LanguageReduction_UsesDeclaredCodeOrFallsBack`; [исходный файл](../../tests/Wordition.Tests/Unit/TokenFileAndErrorTests.cs).

**Шаги:**

1. Вызвать получение сокращённого кода языка.
2. Сравнить объявленные коды и fallback.

**Ожидаемый результат:** ru / en; неизвестное значение использует предусмотренный fallback. Это проверка внутренней функции, не приёмка поддержки произвольного языка API.

**Статус:** Passed; вариантов: 3. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.TokenFileAndErrorTests.LanguageReduction_UsesDeclaredCodeOrFallsBack(value: 99, expected: "99")` — **Passed**, 00:00:00.0028347.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.LanguageReduction_UsesDeclaredCodeOrFallsBack(value: English, expected: "en")` — **Passed**, 00:00:00.0009917.
- `Wordition.Tests.Unit.TokenFileAndErrorTests.LanguageReduction_UsesDeclaredCodeOrFallsBack(value: Russian, expected: "ru")` — **Passed**, 00:00:00.0011568.

**Доказательства:** [скриншот модуля](evidence/screenshots/translation.png), [HTML-отчёт](evidence/report/translation.html), [TRX](evidence/tests.trx).

<a id="tc-54"></a>
## TC-54 — Занятый login не сохраняется обработчиком

- **Приоритет:** H. **Требования:** FR-02.
- **Модуль/подмодуль:** Учётные записи и доступ / Unit.
- **Исходные данные:** Мок возвращает существующего reader
- **Исполнение:** `Register_DuplicateLogin_ThrowsWithoutWriting`; [исходный файл](../../tests/Wordition.Tests/Unit/AuthTests.cs).

**Шаги:**

1. Настроить поиск существующего пользователя.
2. Вызвать RegisterCommandHandler.
3. Проверить исключение и отсутствие Add/Save.

**Ожидаемый результат:** NotUniqueLoginException; нет добавления и сохранения.

**Статус:** Passed; вариантов: 1. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.AuthTests.Register_DuplicateLogin_ThrowsWithoutWriting` — **Passed**, 00:00:00.0176268.

**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).

<a id="tc-55"></a>
## TC-55 — Обработчик login проверяет пароль и наличие пользователя

- **Приоритет:** H. **Требования:** FR-03.
- **Модуль/подмодуль:** Учётные записи и доступ / Unit.
- **Исходные данные:** correct / wrong / missing; PasswordHasher
- **Исполнение:** `Login_Credentials_IssuesTokensOnlyForMatchingPassword`; [исходный файл](../../tests/Wordition.Tests/Unit/AuthTests.cs).

**Шаги:**

1. Подготовить пользователя и корректный хеш либо отсутствие пользователя.
2. Вызвать LoginCommandHandler с каждым набором.
3. Проверить выдачу токенов и записи refresh.

**Ожидаемый результат:** Только correct выдаёт JWT/refresh; wrong/missing не выдают токены и не сохраняют сеанс.

**Статус:** Passed; вариантов: 3. Все перечисленные варианты прошли.

**Фактический результат:**

- `Wordition.Tests.Unit.AuthTests.Login_Credentials_IssuesTokensOnlyForMatchingPassword(input: "correct")` — **Passed**, 00:00:00.3109599.
- `Wordition.Tests.Unit.AuthTests.Login_Credentials_IssuesTokensOnlyForMatchingPassword(input: "missing")` — **Passed**, 00:00:00.1825807.
- `Wordition.Tests.Unit.AuthTests.Login_Credentials_IssuesTokensOnlyForMatchingPassword(input: "wrong")` — **Passed**, 00:00:00.6654844.

**Доказательства:** [скриншот модуля](evidence/screenshots/auth.png), [HTML-отчёт](evidence/report/auth.html), [TRX](evidence/tests.trx).
