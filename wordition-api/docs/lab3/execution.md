# Отчёт выполнения задания 3

## Условия и воспроизводимость

Дата прогона: **31.10.2026**. Все статусы ниже получены разбором сохранённого TRX; если кейс параметризован, учитываются все его варианты. Это новый запуск, не копия результатов ЛР2.

Время из TRX: начало `2026-10-31T10:18:31.9542205+03:00`, окончание `2026-10-31T10:23:08.2505949+03:00` (с часовым смещением источника). SHA-256: `1aac6469628d0b9e598c603733ff822b5310ed9ca8d8688bf9ceb90b3ffb262e`.

Команда полного прогона:

```powershell
dotnet test Wordition.sln --settings tests/coverage.runsettings --collect "XPlat Code Coverage" --logger "trx;LogFileName=tests.trx" --results-directory TestResults/lab3-20261031 -m:1 --no-restore
```

Подключение берётся из WORDITION_TEST_POSTGRES либо User Secrets; значения не выводятся. API работает в WebApplicationFactory/TestServer, не в отдельно запущенном Kestrel. PostgreSQL настоящая, каждый integration/scenario-вариант использует отдельную БД; MyMemory — HTTP-транспортная заглушка. Unit не обращаются к БД. Скриншоты показывают отчёт реального прогона, а не интерфейс frontend и не ответы живого внешнего MyMemory.

## Метрики

| Показатель | Расчёт | Результат |
|---|---|---|
| Успешность TC | 42 / (42 + 13) | 76,36% |
| Выполнение TC | (42 + 13) / 55 | 100% |
| Покрытие FR кейсами | 27 / 27 | 100% |
| Покрытие H-FR кейсами | 22 / 22 | 100% |
| FR с хотя бы одним выполненным TC | 27 / 27 | 100% |
| FR, у которых все связанные TC Passed | 15 / 27 | 55,56% |
| Покрытие кода | 1117 / 1333 | 83,80% |
| Устранение S1 (высокая важность) | 0 / 5 | 0% |
| Устранение S2 (средняя важность) | 0 / 8 | 0% |
| Устранение S3 (низкая важность) | 1 / 1 | 100% |
| Устранение всех дефектов | 1 / 14 | 7,14% |

Низкий DEF-14 исправлен документацией ещё в ЛР1. В текущей итерации исправлено **0** дефектов. Высокие: DEF-03/09/10/12/13; средние: DEF-01/02/04/05/06/07/08/11. Закрытие по обходному пути не засчитывается. DEF-09/13 не прогонялись как TC; их открытый статус сохраняется по реестру, предупреждения NU1903 дополнительно видны при текущей сборке.

Процент FR со всеми связанными Passed — дополнительный показатель, а не полная приёмка FR: отдельные подпункты из раздела 2 плана ещё требуют расширения тестирования.

## Раздельный учёт вариантов xUnit

Выполнено **121** вариантов: **95 Passed**, **26 Failed**, **0 пропущенных**. Описанных TC — 55. Сумма вариантов всех TC равна числу результатов TRX; один вариант не привязан к двум TC.

## Статусы и доказательства

| TC | Приоритет | Итог | Вариантов | Дефект | Скриншот / подробности |
|---|---|---|---|---|---|
| [TC-01](test-cases.md#tc-01) | H | Passed | 5 | — | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-02](test-cases.md#tc-02) | H | Passed | 1 | — | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-03](test-cases.md#tc-03) | H | Passed | 1 | — | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-04](test-cases.md#tc-04) | H | Passed | 3 | — | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-05](test-cases.md#tc-05) | H | Passed | 1 | — | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-06](test-cases.md#tc-06) | H | Passed | 1 | — | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-07](test-cases.md#tc-07) | H | Passed | 4 | — | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-08](test-cases.md#tc-08) | H | Passed | 2 | — | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-09](test-cases.md#tc-09) | H | Passed | 1 | — | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-10](test-cases.md#tc-10) | H | Failed | 1 | DEF-10 | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-11](test-cases.md#tc-11) | H | Failed | 1 | DEF-11 | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-12](test-cases.md#tc-12) | H | Failed | 2 | DEF-05 | [PNG](evidence/screenshots/decks.png), [HTML](evidence/report/decks.html) |
| [TC-13](test-cases.md#tc-13) | H | Passed | 1 | — | [PNG](evidence/screenshots/decks.png), [HTML](evidence/report/decks.html) |
| [TC-14](test-cases.md#tc-14) | H | Passed | 1 | — | [PNG](evidence/screenshots/decks.png), [HTML](evidence/report/decks.html) |
| [TC-15](test-cases.md#tc-15) | H | Passed | 3 | — | [PNG](evidence/screenshots/decks.png), [HTML](evidence/report/decks.html) |
| [TC-16](test-cases.md#tc-16) | H | Passed | 1 | — | [PNG](evidence/screenshots/decks.png), [HTML](evidence/report/decks.html) |
| [TC-17](test-cases.md#tc-17) | M | Passed | 4 | — | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-18](test-cases.md#tc-18) | M | Passed | 1 | — | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-19](test-cases.md#tc-19) | M | Failed | 1 | DEF-01 | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-20](test-cases.md#tc-20) | H | Failed | 2 | DEF-06 | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-21](test-cases.md#tc-21) | M | Failed | 1 | DEF-06 | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-22](test-cases.md#tc-22) | M | Passed | 4 | — | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-23](test-cases.md#tc-23) | M | Failed | 4 | DEF-02 | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-24](test-cases.md#tc-24) | H | Passed | 1 | — | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-25](test-cases.md#tc-25) | H | Passed | 1 | — | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-26](test-cases.md#tc-26) | H | Passed | 3 | — | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-27](test-cases.md#tc-27) | H | Passed | 1 | — | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-28](test-cases.md#tc-28) | H | Passed | 1 | — | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-29](test-cases.md#tc-29) | H | Passed | 1 | — | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-30](test-cases.md#tc-30) | H | Passed | 4 | — | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-31](test-cases.md#tc-31) | H | Failed | 2 | DEF-06 | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-32](test-cases.md#tc-32) | H | Failed | 1 | DEF-03 | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-33](test-cases.md#tc-33) | H | Passed | 3 | — | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-34](test-cases.md#tc-34) | H | Passed | 1 | — | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-35](test-cases.md#tc-35) | H | Passed | 4 | — | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-36](test-cases.md#tc-36) | H | Passed | 4 | — | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-37](test-cases.md#tc-37) | H | Passed | 7 | — | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-38](test-cases.md#tc-38) | H | Passed | 1 | — | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-39](test-cases.md#tc-39) | H | Passed | 3 | — | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-40](test-cases.md#tc-40) | H | Failed | 3 | DEF-04 | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-41](test-cases.md#tc-41) | H | Failed | 1 | DEF-12 | [PNG](evidence/screenshots/cards.png), [HTML](evidence/report/cards.html) |
| [TC-42](test-cases.md#tc-42) | M | Passed | 2 | — | [PNG](evidence/screenshots/translation.png), [HTML](evidence/report/translation.html) |
| [TC-43](test-cases.md#tc-43) | H | Passed | 1 | — | [PNG](evidence/screenshots/translation.png), [HTML](evidence/report/translation.html) |
| [TC-44](test-cases.md#tc-44) | H | Failed | 4 | DEF-07 | [PNG](evidence/screenshots/translation.png), [HTML](evidence/report/translation.html) |
| [TC-45](test-cases.md#tc-45) | M | Failed | 3 | DEF-08 | [PNG](evidence/screenshots/translation.png), [HTML](evidence/report/translation.html) |
| [TC-46](test-cases.md#tc-46) | H | Passed | 5 | — | [PNG](evidence/screenshots/errors.png), [HTML](evidence/report/errors.html) |
| [TC-47](test-cases.md#tc-47) | H | Passed | 4 | — | [PNG](evidence/screenshots/errors.png), [HTML](evidence/report/errors.html) |
| [TC-48](test-cases.md#tc-48) | H | Passed | 1 | — | [PNG](evidence/screenshots/data.png), [HTML](evidence/report/data.html) |
| [TC-49](test-cases.md#tc-49) | H | Passed | 1 | — | [PNG](evidence/screenshots/data.png), [HTML](evidence/report/data.html) |
| [TC-50](test-cases.md#tc-50) | M | Passed | 3 | — | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-51](test-cases.md#tc-51) | M | Passed | 1 | — | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-52](test-cases.md#tc-52) | M | Passed | 1 | — | [PNG](evidence/screenshots/texts.png), [HTML](evidence/report/texts.html) |
| [TC-53](test-cases.md#tc-53) | M | Passed | 3 | — | [PNG](evidence/screenshots/translation.png), [HTML](evidence/report/translation.html) |
| [TC-54](test-cases.md#tc-54) | H | Passed | 1 | — | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |
| [TC-55](test-cases.md#tc-55) | H | Passed | 3 | — | [PNG](evidence/screenshots/auth.png), [HTML](evidence/report/auth.html) |

## Вывод по критериям

Учебный прогон завершён: 55/55 TC выполнены, Blocked/Not run нет, каждый Failed связан с зарегистрированным дефектом. Критерий приёмки приложения **не выполнен**: есть Failed и открытые дефекты S1/S2. Дефекты не исправлялись, ожидания тестов не ослаблялись. Высокое покрытие кода не отменяет эти отказы.

## Материалы

![Итоги нового прогона](evidence/screenshots/summary.png)

- [Общий HTML-отчёт](evidence/report/index.html) и [галерея восьми скриншотов](evidence/README.md).
- [TRX](evidence/tests.trx): отдельные параметры, длительности, ошибки/стек.
- [execution.json](evidence/execution.json): TC, методы и все фактические варианты.
- [coverage.cobertura.xml](evidence/coverage.cobertura.xml): измерение покрытия кода.
- [Журнал сборки](evidence/build.log): результат текущей сборки/предупреждения.
- [Дефекты](defects.md): важность, срочность, воспроизведение, симптомы и обходы.

Для повторного формирования текстов/HTML из нового запуска: `python scripts/lab3-report.py --results TestResults/НОВЫЙ_ПРОГОН`. Скриншоты нужно снять заново после обновления отчёта; генератор их не рисует и не выдаёт старые изображения за новые.
