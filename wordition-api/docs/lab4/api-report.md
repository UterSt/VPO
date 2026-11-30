# API в Postman / Newman

Новый фактический прогон: 57 запросов, 52 Passed, 5 Failed. Проверено 22/22 маршрутов контроллеров (HTTP-метод + шаблон пути). Assertions: 100, из них failed=5.

Коллекция: `tests/acceptance/wordition.postman_collection.json`; окружение: `tests/acceptance/local.postman_environment.json`; импортируются в Postman. Прогон выполнен Newman — официальным CLI runner коллекций Postman. Это не заявление о ручном запуске настольного Postman. JWT извлекается из текстового ответа login и используется в следующих запросах; cookie jar поддерживает refresh/logout. Данные A/B создаются с уникальными login. Секреты и выданные токены в отчёт не экспортируются.

Настоящие Kestrel и PostgreSQL; переводчик вызывает локальный детерминированный HTTP fixture. Внешний MyMemory не нагружается. JSON-структура и значения проверяются для колоды, текста, токенов текста, карточки, интервалов и перевода; статусы проверяются во всех запросах.

[Наглядный отчёт](evidence/postman/index.html) · [сырые безопасные результаты](evidence/postman/results.json) · [машинная сводка](evidence/api-summary.json).

| ID | Метод/путь | FR/NFR | Ожидание / факт | Итог | Дефект |
|---|---|---|---|---|---|
| API-01 | POST `/api/v1/auth/register` | FR-01 | 200 / 200 | Passed | — |
| API-02 | POST `/api/v1/auth/register` | FR-02, FR-27 | 409 / 409 | Passed | — |
| API-03 | POST `/api/v1/auth/register` | FR-01, FR-27 | 400 / 400 | Passed | — |
| API-04 | POST `/api/v1/auth/login` | FR-03 | 401 / 401 | Passed | — |
| API-05 | POST `/api/v1/auth/login` | FR-03, NFR-02 | 200 / 200 | Passed | — |
| API-06 | POST `/api/v1/auth/refresh` | FR-04 | 200 / 200 | Passed | — |
| API-07 | POST `/api/v1/auth/logout` | FR-05 | 200 / 200 | Passed | — |
| API-08 | POST `/api/v1/auth/refresh` | FR-04, FR-05 | 401 / 401 | Passed | — |
| API-09 | POST `/api/v1/auth/login` | FR-03 | 200 / 200 | Passed | — |
| API-10 | GET `/api/v1/cards` | FR-06 | 401 / 401 | Passed | — |
| API-11 | GET `/api/v1/texts/all` | FR-06 | 401 / 401 | Passed | — |
| API-12 | GET `/api/v1/decks` | FR-06 | 401 / 401 | Passed | — |
| API-13 | GET `/api/v1/translation?Word=hello&OriginalLanguage=1&TargetLanguage=0` | FR-06 | 401 / 401 | Passed | — |
| API-14 | POST `/api/v1/decks` | FR-07 | 201 / 201 | Passed | — |
| API-15 | GET `/api/v1/decks` | FR-08 | 200 / 200 | Passed | — |
| API-16 | GET `/api/v1/decks/{{deckA}}` | FR-08 | 200 / 200 | Passed | — |
| API-17 | POST `/api/v1/decks` | FR-07 | 400 / 201 | Failed | DEF-05 |
| API-18 | POST `/api/v1/texts` | FR-10 | 201 / 201 | Passed | — |
| API-19 | GET `/api/v1/texts/all` | FR-14 | 200 / 200 | Passed | — |
| API-20 | GET `/api/v1/texts/{{textA}}` | FR-13, FR-14 | 200 / 200 | Passed | — |
| API-21 | PUT `/api/v1/texts/{{textA}}` | FR-15 | 200 / 200 | Passed | — |
| API-22 | GET `/api/v1/texts/{{textA}}` | FR-15 | 200 / 200 | Passed | — |
| API-23 | POST `/api/v1/texts` | FR-10, FR-27 | 400 / 400 | Passed | — |
| API-24 | POST `/api/v1/cards` | FR-16, FR-17 | 201 / 201 | Passed | — |
| API-25 | GET `/api/v1/cards` | FR-18 | 200 / 200 | Passed | — |
| API-26 | GET `/api/v1/cards/{{cardA}}` | FR-18 | 200 / 200 | Passed | — |
| API-27 | GET `/api/v1/decks/{{deckA}}/cards` | FR-18 | 200 / 200 | Passed | — |
| API-28 | GET `/api/v1/decks/{{deckA}}/cards/due` | FR-19 | 200 / 200 | Passed | — |
| API-29 | PUT `/api/v1/cards/{{cardA}}` | FR-20 | 204 / 204 | Passed | — |
| API-30 | PUT `/api/v1/cards/{{cardA}}/review` | FR-22, FR-23 | 200 / 200 | Passed | — |
| API-31 | PUT `/api/v1/cards/{{cardA}}/review` | FR-22, FR-27 | 400 / 200 | Failed | DEF-04 |
| API-32 | POST `/api/v1/cards` | FR-16, FR-27 | 400 / 500 | Failed | DEF-06 |
| API-33 | GET `/api/v1/translation?Word=hello&OriginalLanguage=1&TargetLanguage=0` | FR-25 | 200 / 200 | Passed | — |
| API-34 | GET `/api/v1/translation?Word=provider-failure&OriginalLanguage=1&TargetLanguage=0` | FR-26 | 502 / 500 | Failed | DEF-07 |
| API-35 | GET `/api/v1/no-such-resource` | FR-27 | 404 / 404 | Passed | — |
| API-36 | GET `/api/v1/cards/00000000-0000-0000-0000-000000000001` | FR-18, FR-27 | 404 / 404 | Passed | — |
| API-37 | GET `/api/v1/cards/not-a-guid` | FR-27 | 400 / 400 | Passed | — |
| API-38 | POST `/api/v1/auth/register` | FR-01 | 200 / 200 | Passed | — |
| API-39 | POST `/api/v1/auth/login` | FR-03 | 200 / 200 | Passed | — |
| API-40 | POST `/api/v1/decks` | FR-07 | 201 / 201 | Passed | — |
| API-41 | GET `/api/v1/cards/{{cardA}}` | FR-18, NFR-01 | 404 / 404 | Passed | — |
| API-42 | PUT `/api/v1/cards/{{cardA}}` | FR-20, NFR-01 | 404 / 404 | Passed | — |
| API-43 | DELETE `/api/v1/cards/{{cardA}}` | FR-21, NFR-01 | 404 / 404 | Passed | — |
| API-44 | PUT `/api/v1/cards/{{cardA}}/review` | FR-23, NFR-01 | 404 / 404 | Passed | — |
| API-45 | GET `/api/v1/decks/{{deckA}}` | FR-08, NFR-01 | 404 / 404 | Passed | — |
| API-46 | DELETE `/api/v1/decks/{{deckA}}` | FR-09, NFR-01 | 404 / 404 | Passed | — |
| API-47 | GET `/api/v1/texts/{{textA}}` | FR-14, NFR-01 | 404 / 404 | Passed | — |
| API-48 | PUT `/api/v1/texts/{{textA}}` | FR-15, NFR-01 | 404 / 404 | Passed | — |
| API-49 | DELETE `/api/v1/texts/{{textA}}` | FR-15, NFR-01 | 404 / 404 | Passed | — |
| API-50 | GET `/api/v1/cards` | FR-18, NFR-01 | 200 / 200 | Passed | — |
| API-51 | PUT `/api/v1/cards/{{cardA}}` | FR-20, NFR-01 | 404 / 204 | Failed | DEF-03 |
| API-52 | DELETE `/api/v1/cards/{{cardA}}` | FR-21 | 204 / 204 | Passed | — |
| API-53 | GET `/api/v1/cards/{{cardA}}` | FR-21 | 404 / 404 | Passed | — |
| API-54 | DELETE `/api/v1/texts/{{textA}}` | FR-15 | 200 / 200 | Passed | — |
| API-55 | GET `/api/v1/texts/{{textA}}` | FR-15 | 404 / 404 | Passed | — |
| API-56 | DELETE `/api/v1/decks/{{deckA}}` | FR-09 | 204 / 204 | Passed | — |
| API-57 | GET `/api/v1/decks/{{deckA}}` | FR-09 | 404 / 404 | Passed | — |

## Инвентаризация маршрутов

- `DELETE /api/v1/cards/{id}`
- `DELETE /api/v1/decks/{id}`
- `DELETE /api/v1/texts/{id}`
- `GET /api/v1/cards`
- `GET /api/v1/cards/{id}`
- `GET /api/v1/decks`
- `GET /api/v1/decks/{id}`
- `GET /api/v1/decks/{id}/cards`
- `GET /api/v1/decks/{id}/cards/due`
- `GET /api/v1/texts/all`
- `GET /api/v1/texts/{id}`
- `GET /api/v1/translation`
- `POST /api/v1/auth/login`
- `POST /api/v1/auth/logout`
- `POST /api/v1/auth/refresh`
- `POST /api/v1/auth/register`
- `POST /api/v1/cards`
- `POST /api/v1/decks`
- `POST /api/v1/texts`
- `PUT /api/v1/cards/{id}`
- `PUT /api/v1/cards/{id}/review`
- `PUT /api/v1/texts/{id}`
