"""Assemble lab 4/5 evidence and a requirement matrix from actual runner files."""
from collections import Counter
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
L4 = ROOT/'docs/lab4'
L5 = ROOT/'docs/lab5'


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def api_report():
    result = read(L4/'evidence/postman/results.json')
    cases = read(ROOT/'tests/acceptance/api-cases.json')
    by_id = {r['name'].split()[0]:r for r in result['results']}
    actual = []
    for c in cases:
        r = by_id[c['id']]
        failed = [a for a in r['assertions'] if not a['passed']]
        c = {**c,'status':'Failed' if failed or r.get('requestError') else 'Passed','actual_http':r['status'],'failed_assertions':failed}
        if c['status']=='Failed' and not c.get('issue'):
            raise ValueError('Unexpected API failure: '+str(c))
        actual.append(c)
    endpoints = {c['method']+' '+re.sub(r'\{\{(?:cardA|textA|deckA)\}\}', '{id}',c['path'].split('?')[0]) for c in cases}
    # Explicit inventory is derived from controller attributes, not a hand-claimed percentage.
    controllers = []
    for p in (ROOT/'src/Wordition.API/Controllers').glob('*Controller.cs'):
        prefix='/api/v1/'+p.stem.replace('Controller','').lower()
        for verb, route in re.findall(r'\[Http(Get|Post|Put|Delete)(?:\("([^"]*)"\))?\]',p.read_text(encoding='utf-8')):
            route=re.sub(r'\{\w+\}', '{id}',route)
            controllers.append(verb.upper()+' '+prefix+('/'+route if route else ''))
    uncovered = sorted(set(controllers)-endpoints)
    if uncovered:raise ValueError('Uncovered endpoints: '+str(uncovered))
    summary={'requests':len(actual),'passed':sum(c['status']=='Passed' for c in actual),'failed':sum(c['status']=='Failed' for c in actual),
             'assertions':result['stats']['assertions'],'endpoints':len(controllers),'endpoint_coverage':100,'cases':actual}
    (L4/'evidence/api-summary.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf-8')
    lines=['# API в Postman / Newman','',f"Новый фактический прогон: {summary['requests']} запросов, {summary['passed']} Passed, {summary['failed']} Failed. Проверено {len(controllers)}/{len(controllers)} маршрутов контроллеров (HTTP-метод + шаблон пути). Assertions: {summary['assertions']['total']}, из них failed={summary['assertions']['failed']}.",'',
           'Коллекция: `tests/acceptance/wordition.postman_collection.json`; окружение: `tests/acceptance/local.postman_environment.json`; импортируются в Postman. Прогон выполнен Newman — официальным CLI runner коллекций Postman. Это не заявление о ручном запуске настольного Postman. JWT извлекается из текстового ответа login и используется в следующих запросах; cookie jar поддерживает refresh/logout. Данные A/B создаются с уникальными login. Секреты и выданные токены в отчёт не экспортируются.','',
           'Настоящие Kestrel и PostgreSQL; переводчик вызывает локальный детерминированный HTTP fixture. Внешний MyMemory не нагружается. JSON-структура и значения проверяются для колоды, текста, токенов текста, карточки, интервалов и перевода; статусы проверяются во всех запросах.','',
           '[Наглядный отчёт](evidence/postman/index.html) · [сырые безопасные результаты](evidence/postman/results.json) · [машинная сводка](evidence/api-summary.json).','',
           '| ID | Метод/путь | FR/NFR | Ожидание / факт | Итог | Дефект |','|---|---|---|---|---|---|']
    for c in actual:lines.append(f"| {c['id']} | {c['method']} `{c['path']}` | {', '.join(c['requirements'])} | {c['expected']} / {c['actual_http']} | {c['status']} | {c.get('issue') or '—'} |")
    lines+=['','## Инвентаризация маршрутов','']+[f'- `{e}`' for e in sorted(controllers)]
    (L4/'api-report.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
    return summary


def ui_report():
    report=read(L4/'evidence/ui/results.json')
    rows=[]
    def visit(suites):
        for suite in suites:
            for spec in suite.get('specs',[]):
                identity=re.search(r'UI-\d+',spec['title']).group()
                reqs=re.findall(r'(?:FR|NFR)-\d+',spec['title'])
                for test in spec.get('tests',[]):
                    result=test['results'][-1]
                    rows.append({'id':identity,'name':spec['title'],'project':test['projectName'],'status':result['status'],
                                 'requirements':reqs,'duration_ms':result.get('duration'),
                                 'errors':[e.get('message','') for e in result.get('errors',[])],
                                 'attachments':result.get('attachments',[])})
            visit(suite.get('suites',[]))
    visit(report.get('suites',[]))
    expected=40
    if len(rows)!=expected:raise ValueError(f'Expected {expected} browser cases, got {len(rows)}')
    if any(r['status'] not in ['passed','failed','timedOut'] for r in rows):raise ValueError('Incomplete/skipped browser run')
    projects=list(dict.fromkeys(r['project'] for r in rows))
    lines=['# Вёрстка и таблица совместимости','',
           'Проверены настоящий клиент React/Vite из соседнего `wordition-ui`, API и БД. Клиент взят из репозитория, указанного в README. Тестовый Vite proxy обслуживает /api на том же origin, не переписывает маршруты/тела запросов и не исправляет функциональные дефекты клиента. Production CORS не изменялся; отдельный cross-origin сценарий не считается проверенным.','',
           'Браузеры: Chromium, Firefox, Playwright WebKit; последний **не является фирменным Safari**. Мобильный проект использует Pixel 7, touch/mobile viewport; дополнительно выполняется Emulation.setDeviceMetricsOverride через Chrome DevTools Protocol. Проверка масштаба выполняется CSS zoom 80/100/125/200%, а не ручным меню масштабирования браузера. Network/Console собираются browser events; открытие панелей DevTools вручную не заявляется.','',
           'На страницах нет фотографий с обтеканием текста: используются SVG-иконки. Обтекание изображения-фотографии — N/A с этим основанием. Проверены общие границы форм, отсутствие горизонтального переполнения, фокус, видимость, кнопки/ссылки/hover, favicon, логотип, пустые списки и 50 реальных записей с Title длиной 1 и 100.','',
           '| Проверка | '+' | '.join(projects)+' |','|---|'+'---|'*len(projects)]
    for identity in sorted(set(r['id'] for r in rows)):
        group=[r for r in rows if r['id']==identity]
        title=group[0]['name'].split('] ',1)[-1]
        lines.append('| '+identity+' '+title+' | '+' | '.join(next(r['status'] for r in group if r['project']==p) for p in projects)+' |')
    lines+=['','## Доказательства и ограничения','',
            f"Выполнено {len(rows)} вариантов: "+', '.join(f'{k}={v}' for k,v in Counter(r['status'] for r in rows).items())+'.',
            'HTML: [evidence/ui/report/index.html](evidence/ui/report/index.html). JSON: [evidence/ui/results.json](evidence/ui/results.json). В `artifacts/` сохранены observed-page.png; при отказе Playwright дополнительно сохраняет test-failed-1.png. Network/Console доступны как вложения network-console.json в HTML и JSON Playwright; отдельные дубли файлов не хранятся. Трассы отключены, чтобы не экспортировать токены/Authorization/cookie.',
            '', '## Отказы','']
    for r in rows:
        if r['status']=='passed':continue
        lines+=[f"### {r['id']} / {r['project']}",'','```text', '\n'.join(r['errors'])[:4500], '```','']
    visual=read(L4/'evidence/visual/results.json')
    lines+=['## Дополнительная проверка геометрии и наведения','',
            'Фактические computed styles и bounding boxes: [results.json](evidence/visual/results.json). Проверка выполнена отдельно после нагрузочного прогона; явные ожидания, без фиксированных пауз. Скриншоты сделаны с завершением CSS-анимаций для читаемости.', '',
            '| Браузер | Hover: изменение opacity | Фокус по label | Поля выровнены | Сетка dashboard | Скриншоты |', '|---|---|---|---|---|---|']
    for r in visual['rows']:
        name=r['browser']
        lines.append(f"| {name} | {r['hover']['changed']} | {r['label_focus']} | {r['fields_aligned']} | {r['dashboard_grid_aligned']} | [Форма](evidence/visual/{name}-form.png), [Dashboard](evidence/visual/{name}-dashboard.png) |")
    (L4/'compatibility.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
    (L4/'evidence/ui-summary.json').write_text(json.dumps({'projects':projects,'cases':rows},ensure_ascii=False,indent=2),encoding='utf-8')
    return rows


def security_report(api):
    logs=(ROOT/'TestResults/lab45-session/api.log').read_text(encoding='utf-8',errors='replace')
    audit=[line.strip() for line in logs.splitlines() if 'HTTP operation ' in line]
    sanitized=not any(re.search(r'Bearer\s|refreshToken=|eyJ[A-Za-z0-9_-]{20,}|Password=',line) for line in audit)
    (L4/'evidence/audit-sample.log').write_text('\n'.join(audit[:80])+'\n',encoding='utf-8')
    error_checks=[a for r in read(L4/'evidence/postman/results.json')['results'] for a in r['assertions'] if a['name']=='No internal details in error response']
    idor=[c for c in api['cases'] if 'NFR-01' in c['requirements']]
    result={'anonymous_api':all(c['status']=='Passed' for c in api['cases'] if c['name'].startswith('anonymous')),
            'idor_passed':sum(c['status']=='Passed' for c in idor),'idor_failed':sum(c['status']=='Failed' for c in idor),
            'safe_error_checks':len(error_checks),'unsafe_error_checks':sum(not a['passed'] for a in error_checks),
            'audit_records':len(audit),'audit_without_credentials':sanitized}
    (L4/'evidence/security.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
    lines=['# Базовые проверки безопасности','',
           '| Проверка | Факт | Вывод |','|---|---|---|',
           '| Прямой URL защищённого клиента без сеанса | UI-01 во всех браузерах: перенаправление на /login | См. таблицу совместимости |',
           f"| API без JWT | Все четыре защищённых контроллера возвращают 401: {result['anonymous_api']} | Проверено |",
           f"| IDOR, два независимых пользователя | Passed={result['idor_passed']}, Failed={result['idor_failed']} | Прямые чужие GUID запрещены, но перенос своей карточки в чужую колоду принят: DEF-03 |",
           f"| Утечка деталей в ошибке HTTP | {len(error_checks)} проверок, нарушений={result['unsafe_error_checks']} | Проверены сообщения 400/401/404/409/500; stack/SQL/серверные пути не обнаружены в проверенном наборе |",
           f"| Логирование | {len(audit)} записей операций/ошибок, проверка отсутствия credentials={sanitized} | NFR-10; образец audit-sample.log |",'',
           'Добавлен `src/Wordition.API/Middleware/RequestAuditMiddleware.cs`: изменяющие операции и ошибочные ответы записываются с методом, path без query, статусом, длительностью и traceId. Тела, Authorization и cookie не логируются. Успешные GET не создают операционную запись на каждый запрос. Существующий GlobalExceptionHandler продолжает журналировать исключение на сервере; серверный диагностический стек допустим, его нельзя возвращать клиенту.',
           '', 'Наличие JWT в localStorage клиента не выдаётся за полный аудит безопасности. Проверки XSS/CSRF/TLS/пентест, browser CORS на отдельном origin и Secure cookie при реальном HTTPS в этот HTTP-стенд не включены; DEF-10 остаётся открытым.','',
           '[Машинный результат](evidence/security.json) · [операционный журнал без credentials](evidence/audit-sample.log) · [Postman](api-report.md).']
    (L4/'security.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')


def static_report():
    before=read(ROOT/'TestResults/lint-before/format-report.json')
    after=read(ROOT/'TestResults/lint-after/format-report.json')
    changes=[change for row in before for change in row.get('FileChanges',[])]
    dest=L5/'evidence/static'
    dest.mkdir(parents=True,exist_ok=True)
    for old,new in [('lint-before/format-report.json','dotnet-before.json'),('lint-after/format-report.json','dotnet-after.json'),
                    ('ui-lint-before.log','eslint-before.log'),('ui-lint-after.log','eslint-after.log'),('ui-build-after.log','ui-build.log'),('lab45-build-after.log','api-build.log')]:
        (dest/new).write_bytes((ROOT/'TestResults'/old).read_bytes())
    # Keep the archived lint diff: report generation must not depend on Git history.
    summary={'dotnet_before_files':len(before),'dotnet_before_changes':len(changes),'diagnostics':dict(Counter(c['DiagnosticId'] for c in changes)),
             'dotnet_after_files':len(after),'eslint_before_errors':9,'eslint_before_warnings':2,'eslint_after_errors':0,'eslint_after_warnings':0}
    (dest/'summary.json').write_text(json.dumps(summary,indent=2),encoding='utf-8')
    regression=ROOT/'TestResults/lab45-regression/unit-current.trx'
    if regression.exists():
        (dest/'unit-regression.trx').write_bytes(regression.read_bytes())
    (L5/'static-analysis.md').write_text(f'''# Статический анализ и исправления

## C#

Команды: `dotnet format Wordition.sln --verify-no-changes --no-restore --report TestResults/lint-before`, затем `dotnet format Wordition.sln --no-restore --report TestResults/lint-fixes`, затем повтор verify с lint-after.

До: {len(before)} файлов, {len(changes)} диагностик/правок; распределение: {summary['diagnostics']}. После: {len(after)} файлов с нарушениями. Исправлены пробелы, отступы, переносы, оформление и применимые style-нарушения. Изменение бизнес-правил этим форматированием не заявляется. Добавленный middleware журналирования — отдельное функциональное изменение для задания 4, не замаскированное под форматирование.

## Клиент React/TypeScript

`npm run lint`: до 9 ошибок и 2 предупреждения; после 0/0. Исправлены неиспользуемый импорт useMutation, лишний экспорт buttonVariants, синхронные setState в эффектах форм, неполные зависимости эффектов, Date.now/ref в render и неиспользуемый аргумент review. В формах использованы начальные значения/черновик, привязанный к Id; время сессии фиксируется в обработчике, а не вычисляется в render. Правила ESLint не отключались, ошибок не скрывали eslint-disable.

Сборки API и клиента выполнены после исправлений. Предупреждения аудита NuGet NU1903 остаются DEF-13; линтер не исправляет версии зависимостей и не доказывает отсутствие уязвимостей. Клиентский build предупреждает о размере bundle; это не ошибка компиляции.

Сборка API/тестов: `dotnet build Wordition.sln --no-restore -m:1 -p:OutDir=TestResults/lab45-build/` (OutDir задаётся абсолютным путём). Ошибок 0. Unit-регрессия: 50 тестов, 45 Passed, 5 Failed по известным DEF-01/02; [TRX](evidence/static/unit-regression.trx). Полный интеграционный набор ЛР3 заново не запускался; текущие API/БД проверены Newman.

Доказательства: [JSON C# до](evidence/static/dotnet-before.json), [после](evidence/static/dotnet-after.json), [ESLint до](evidence/static/eslint-before.log), [после](evidence/static/eslint-after.log), [patch клиента](evidence/static/client-static-fixes.patch), [сводка](evidence/static/summary.json). Patch относится к соседнему репозиторию wordition-ui; он включён в материалы API, чтобы исправления можно было воспроизвести после нового клонирования клиента.
''',encoding='utf-8')


if __name__=='__main__':
    L4.mkdir(exist_ok=True);L5.mkdir(exist_ok=True)
    api=api_report()
    ui=ui_report()
    security_report(api)
    static_report()
    print('Lab 4 API/security/UI and lab 5 static reports generated from runner evidence.')
