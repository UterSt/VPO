# Статический анализ и исправления

## C#

Команды: `dotnet format Wordition.sln --verify-no-changes --no-restore --report TestResults/lint-before`, затем `dotnet format Wordition.sln --no-restore --report TestResults/lint-fixes`, затем повтор verify с lint-after.

До: 66 файлов, 246 диагностик/правок; распределение: {'WHITESPACE': 246}. После: 0 файлов с нарушениями. Исправлены пробелы, отступы, переносы, оформление и применимые style-нарушения. Изменение бизнес-правил этим форматированием не заявляется. Добавленный middleware журналирования — отдельное функциональное изменение для задания 4, не замаскированное под форматирование.

## Клиент React/TypeScript

`npm run lint`: до 9 ошибок и 2 предупреждения; после 0/0. Исправлены неиспользуемый импорт useMutation, лишний экспорт buttonVariants, синхронные setState в эффектах форм, неполные зависимости эффектов, Date.now/ref в render и неиспользуемый аргумент review. В формах использованы начальные значения/черновик, привязанный к Id; время сессии фиксируется в обработчике, а не вычисляется в render. Правила ESLint не отключались, ошибок не скрывали eslint-disable.

Сборки API и клиента выполнены после исправлений. Предупреждения аудита NuGet NU1903 остаются DEF-13; линтер не исправляет версии зависимостей и не доказывает отсутствие уязвимостей. Клиентский build предупреждает о размере bundle; это не ошибка компиляции.

Сборка API/тестов: `dotnet build Wordition.sln --no-restore -m:1 -p:OutDir=TestResults/lab45-build/` (OutDir задаётся абсолютным путём). Ошибок 0. Unit-регрессия: 50 тестов, 45 Passed, 5 Failed по известным DEF-01/02; [TRX](evidence/static/unit-regression.trx). Полный интеграционный набор ЛР3 заново не запускался; текущие API/БД проверены Newman.

Доказательства: [JSON C# до](evidence/static/dotnet-before.json), [после](evidence/static/dotnet-after.json), [ESLint до](evidence/static/eslint-before.log), [после](evidence/static/eslint-after.log), [patch клиента](evidence/static/client-static-fixes.patch), [сводка](evidence/static/summary.json). Patch относится к соседнему репозиторию wordition-ui; он включён в материалы API, чтобы исправления можно было воспроизвести после нового клонирования клиента.
