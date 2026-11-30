# Задание 4 — клиент, API и безопасность

Итоговый срез: 29.11.2026. Проверялись настоящий React-клиент, Kestrel и отдельная PostgreSQL. Переводчик заменён локальным HTTP fixture. Launcher и прогоны задания 4/5 не читают User Secrets.

## Что сделано по условию

| Пункт | Выполненная работа | Где смотреть |
|---|---|---|
| 1. Вёрстка и совместимость | 10 проверок в Chromium, Firefox, WebKit и мобильном Chromium: ширины, CSS zoom, формы, фокус, навигация, логотип, favicon, пустые/большие списки, короткие/длинные строки, Network/Console. Отдельно измерены hover и геометрия в трёх браузерах. | [Таблица совместимости](compatibility.md), [HTML Playwright](evidence/ui/report/index.html), [геометрия и скриншоты](evidence/visual/results.json) |
| 2. API в Postman | 57 запросов, 100 assertions, позитивные/негативные проверки, JWT из login, cookie jar, пользователи A/B, все 22 маршрута. Выполнен Newman, сохранён HTML. | [API-отчёт](api-report.md), [коллекция](../../tests/acceptance/wordition.postman_collection.json), [окружение](../../tests/acceptance/local.postman_environment.json), [HTML](evidence/postman/index.html) |
| 3. Безопасность | Прямые URL без сеанса/JWT, IDOR с двумя пользователями, безопасные HTTP-ошибки, операционный журнал без credentials. | [Безопасность](security.md), [дефекты](defects.md), [реестр](../../ISSUES.md) |
| 4. UI-автоматизация | Playwright, Page Object, собственные данные каждого теста, ожидания по условиям, screenshot при отказе. | [Page Objects](../../tests/acceptance/ui/pages.cjs), [тесты](../../tests/acceptance/ui/compatibility.spec.cjs), [конфигурация](../../tests/acceptance/playwright.config.cjs) |

Факт: **API 52 Passed / 5 Failed**, браузерные варианты **20 Passed / 20 Failed**. Падения сохранены: клиент использует устаревшие API-контракты; есть серверные дефекты. Описаны DEF-15–19, повторно подтверждён IDOR DEF-03. Выполнение проверок не означает успешную приёмку приложения.

WebKit — движок Playwright, не установленный Safari. Масштаб проверен CSS zoom, мобильная эмуляция — Playwright и CDP. Ручное открытие DevTools и масштаб через меню браузера не заявляются. На страницах только SVG-иконки; обтекание фотографий неприменимо. Cross-origin CORS и HTTPS-cookie требуют отдельного окружения.

## Повторный запуск

Нужны .NET SDK 10, PostgreSQL с правом создавать БД, Node.js/npm, соседний `wordition-ui`. Исходные версии: API `5fc948b5b03a1cba30d1deaa80330bde0ab2607b`, [клиент](https://github.com/UterSt/wordition-ui) `e0a46536444b944262d059c5a2eea48cb35542e4`. Исправления ESLint клиента сохранены как [patch](../lab5/evidence/static/client-static-fixes.patch); функциональные маршруты ради успешных тестов не менялись.

Из корня API, до запуска стенда:

```powershell
dotnet build Wordition.sln
npm --prefix ../wordition-ui ci
npm --prefix tests/acceptance ci
Push-Location tests/acceptance
npx playwright install chromium firefox webkit
Pop-Location
```

В терминале запуска самостоятельно задайте подключение; настоящий пароль не сохраняйте в проекте:

```powershell
$env:WORDITION_TEST_POSTGRES = 'Host=localhost;Port=5432;Username=postgres;Password=<ваш пароль>'
dotnet run --project tools/LabEnvironment -- TestResults/lab45-session
```

Launcher читает только эту переменную, создаёт БД `wordition_lab45_<GUID>`, запускает API на `http://127.0.0.1:5099` в Production и fixture на 5100. Дождитесь `READY`. Подключение, JWT-ключ и токены не экспортируются в session.json.

В другом терминале:

```powershell
Push-Location tests/acceptance
npm run postman
npm run ui
npm run ui:report
Pop-Location
```

Playwright сам запускает тестовый Vite на `http://127.0.0.1:4173` на время тестов. Для обычного просмотра клиента:

```powershell
Push-Location tests/acceptance
$env:VITE_API_URL = 'http://127.0.0.1:4173'
node ../../../wordition-ui/node_modules/vite/bin/vite.js --config vite.lab.mjs
Pop-Location
```

Дополнительная геометрия/hover: `node tests/acceptance/visual-audit.cjs`. Открыть API-отчёт: `Start-Process docs/lab4/evidence/postman/index.html`. При зарегистрированных дефектах тесты возвращают ненулевой код; отключать assertions ради зелёного отчёта не нужно.

После всех проверок остановить стенд из корня API:

```powershell
New-Item -ItemType File -Force TestResults/lab45-session/stop
```

Launcher завершает собственный API и удаляет свою временную БД, записывает cleanup.json. Служба PostgreSQL продолжает работать. Тестовые данные в удалённой БД исчезнут, сохранённые отчёты останутся.
