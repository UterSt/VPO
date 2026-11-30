# Приоритеты и матрица трассировки

Приоритеты требований установлены для плана ЛР3: H — основные операции, доступ и целостность; M — ввод/импорт/перевод как дополнительные возможности. Это дополнение к ЛР1, идентификаторы и нормативный смысл FR не меняются. Наличие связи означает покрытие проектирования, а не подтверждение всех подпунктов FR.

Каждый пункт CL имеет позитивный P и негативный N вариант в [чек-листе](checklist.md). Не все проверки чек-листа автоматизированы; конкретный исполненный объём задан шагами TC. Поля JSON execution.json обеспечивают машинную связь TC → метод → варианты TRX.

| Требование | Приоритет | Чек-лист | Тест-кейсы | Итог связанных кейсов |
|---|---|---|---|---|
| FR-01 | H | CL-01-P / CL-01-N | [TC-01](test-cases.md#tc-01), [TC-03](test-cases.md#tc-03), [TC-48](test-cases.md#tc-48) | Связанные TC Passed |
| FR-02 | H | CL-02-P / CL-02-N | [TC-02](test-cases.md#tc-02), [TC-11](test-cases.md#tc-11), [TC-54](test-cases.md#tc-54) | Есть Failed |
| FR-03 | H | CL-03-P / CL-03-N | [TC-02](test-cases.md#tc-02), [TC-06](test-cases.md#tc-06), [TC-08](test-cases.md#tc-08), [TC-55](test-cases.md#tc-55) | Связанные TC Passed |
| FR-04 | H | CL-04-P / CL-04-N | [TC-02](test-cases.md#tc-02), [TC-04](test-cases.md#tc-04), [TC-06](test-cases.md#tc-06), [TC-48](test-cases.md#tc-48) | Связанные TC Passed |
| FR-05 | H | CL-05-P / CL-05-N | [TC-05](test-cases.md#tc-05), [TC-06](test-cases.md#tc-06), [TC-48](test-cases.md#tc-48) | Связанные TC Passed |
| FR-06 | H | CL-06-P / CL-06-N | [TC-07](test-cases.md#tc-07) | Связанные TC Passed |
| FR-07 | H | CL-07-P / CL-07-N | [TC-12](test-cases.md#tc-12), [TC-13](test-cases.md#tc-13) | Есть Failed |
| FR-08 | H | CL-08-P / CL-08-N | [TC-13](test-cases.md#tc-13), [TC-14](test-cases.md#tc-14), [TC-16](test-cases.md#tc-16) | Связанные TC Passed |
| FR-09 | H | CL-09-P / CL-09-N | [TC-14](test-cases.md#tc-14), [TC-15](test-cases.md#tc-15), [TC-16](test-cases.md#tc-16) | Связанные TC Passed |
| FR-10 | M | CL-10-P / CL-10-N | [TC-17](test-cases.md#tc-17), [TC-24](test-cases.md#tc-24) | Связанные TC Passed |
| FR-11 | M | CL-11-P / CL-11-N | [TC-18](test-cases.md#tc-18), [TC-19](test-cases.md#tc-19), [TC-50](test-cases.md#tc-50), [TC-52](test-cases.md#tc-52) | Есть Failed |
| FR-12 | M | CL-12-P / CL-12-N | [TC-20](test-cases.md#tc-20), [TC-21](test-cases.md#tc-21), [TC-50](test-cases.md#tc-50), [TC-51](test-cases.md#tc-51) | Есть Failed |
| FR-13 | M | CL-13-P / CL-13-N | [TC-22](test-cases.md#tc-22), [TC-23](test-cases.md#tc-23), [TC-24](test-cases.md#tc-24) | Есть Failed |
| FR-14 | H | CL-14-P / CL-14-N | [TC-14](test-cases.md#tc-14), [TC-24](test-cases.md#tc-24), [TC-25](test-cases.md#tc-25) | Связанные TC Passed |
| FR-15 | H | CL-15-P / CL-15-N | [TC-14](test-cases.md#tc-14), [TC-24](test-cases.md#tc-24), [TC-25](test-cases.md#tc-25), [TC-26](test-cases.md#tc-26), [TC-49](test-cases.md#tc-49) | Связанные TC Passed |
| FR-16 | H | CL-16-P / CL-16-N | [TC-15](test-cases.md#tc-15), [TC-27](test-cases.md#tc-27), [TC-28](test-cases.md#tc-28), [TC-29](test-cases.md#tc-29), [TC-31](test-cases.md#tc-31), [TC-34](test-cases.md#tc-34) | Есть Failed |
| FR-17 | H | CL-17-P / CL-17-N | [TC-29](test-cases.md#tc-29), [TC-38](test-cases.md#tc-38) | Связанные TC Passed |
| FR-18 | H | CL-18-P / CL-18-N | [TC-13](test-cases.md#tc-13), [TC-16](test-cases.md#tc-16), [TC-29](test-cases.md#tc-29), [TC-30](test-cases.md#tc-30), [TC-34](test-cases.md#tc-34), [TC-35](test-cases.md#tc-35) | Связанные TC Passed |
| FR-19 | H | CL-19-P / CL-19-N | [TC-33](test-cases.md#tc-33) | Связанные TC Passed |
| FR-20 | H | CL-20-P / CL-20-N | [TC-16](test-cases.md#tc-16), [TC-30](test-cases.md#tc-30), [TC-32](test-cases.md#tc-32), [TC-34](test-cases.md#tc-34), [TC-35](test-cases.md#tc-35), [TC-49](test-cases.md#tc-49) | Есть Failed |
| FR-21 | H | CL-21-P / CL-21-N | [TC-16](test-cases.md#tc-16), [TC-30](test-cases.md#tc-30), [TC-35](test-cases.md#tc-35), [TC-39](test-cases.md#tc-39) | Связанные TC Passed |
| FR-22 | H | CL-22-P / CL-22-N | [TC-36](test-cases.md#tc-36), [TC-40](test-cases.md#tc-40) | Есть Failed |
| FR-23 | H | CL-23-P / CL-23-N | [TC-30](test-cases.md#tc-30), [TC-34](test-cases.md#tc-34), [TC-35](test-cases.md#tc-35), [TC-36](test-cases.md#tc-36), [TC-37](test-cases.md#tc-37), [TC-38](test-cases.md#tc-38) | Связанные TC Passed |
| FR-24 | H | CL-24-P / CL-24-N | [TC-34](test-cases.md#tc-34), [TC-36](test-cases.md#tc-36), [TC-37](test-cases.md#tc-37), [TC-38](test-cases.md#tc-38), [TC-39](test-cases.md#tc-39), [TC-40](test-cases.md#tc-40), [TC-41](test-cases.md#tc-41), [TC-49](test-cases.md#tc-49) | Есть Failed |
| FR-25 | M | CL-25-P / CL-25-N | [TC-42](test-cases.md#tc-42), [TC-45](test-cases.md#tc-45), [TC-53](test-cases.md#tc-53) | Есть Failed |
| FR-26 | H | CL-26-P / CL-26-N | [TC-43](test-cases.md#tc-43), [TC-44](test-cases.md#tc-44) | Есть Failed |
| FR-27 | H | CL-27-P / CL-27-N | [TC-02](test-cases.md#tc-02), [TC-20](test-cases.md#tc-20), [TC-26](test-cases.md#tc-26), [TC-27](test-cases.md#tc-27), [TC-31](test-cases.md#tc-31), [TC-35](test-cases.md#tc-35), [TC-40](test-cases.md#tc-40), [TC-43](test-cases.md#tc-43), [TC-44](test-cases.md#tc-44), [TC-46](test-cases.md#tc-46), [TC-47](test-cases.md#tc-47) | Есть Failed |

## Нефункциональные требования

| Требование | Кейсы / источник | Ограничение текущего прогона |
|---|---|---|
| NFR-01 | TC-28, TC-30, TC-32 | Чужой перенос выявляет DEF-03; полного аудита безопасности нет. |
| NFR-02 | TC-03, TC-08, TC-09 | Проверяются хеширование/claims/подпись; соответствие конкретной DB-cookie пары отдельно не утверждается. |
| NFR-03 | TC-10 | Проверяется Secure; отсутствие атрибута воспроизведено, полный набор атрибутов требует отдельного кейса. |
| NFR-04 | Сборка / подготовка БД; отчёт ЛР1 | Чистые миграции проходят при подготовке integration. Реальный перезапуск — историческая ЛР1, сейчас не повторялся. |
| NFR-05 | TC-41 | Реальный триггер PostgreSQL воспроизводит частичное сохранение. |
| NFR-06 | Сборка / подготовка БД; отчёт ЛР1 | Сборка текущего решения проверена; отдельный OpenAPI smoke — историческая ЛР1. |
| NFR-07 | Сборка / подготовка БД; отчёт ЛР1 | Текущая сборка выдаёт NU1903; эксплуатация уязвимостей не проверялась. |
