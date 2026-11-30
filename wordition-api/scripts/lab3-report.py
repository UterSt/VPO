"""Build lab 3 traceability, Markdown and HTML from real VSTest TRX results.

Usage: python scripts/lab3-report.py --results TestResults/lab3-20261031
No database access or third-party Python packages are needed.
"""
import argparse
import hashlib
import html
import json
from pathlib import Path
import re
import shutil
import xml.etree.ElementTree as ET
from collections import Counter

ROOT = Path(__file__).resolve().parents[1]
DOC = ROOT / "docs/lab3"
NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
MODULES = {"auth": "Учётные записи и доступ", "decks": "Колоды", "texts": "Тексты и импорт",
           "cards": "Карточки и повторения", "translation": "Перевод", "errors": "Обработка ошибок", "data": "Данные и репозитории"}
MEDIUM = {10, 11, 12, 13, 25}


def priority(req):
    return "M" if req.startswith("FR-") and int(req[3:]) in MEDIUM else "H"


def pct(a, b):
    return f"{100*a/b:.2f}%".replace(".", ",") if b else "N/A"


def safe_md(s):
    return s.replace("|", "\\|").replace("\n", "<br>")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--results", required=True, help="Directory containing tests.trx and collector coverage")
    args = parser.parse_args()
    run = (ROOT / args.results).resolve()
    trx = run / "tests.trx"
    tree = ET.parse(trx).getroot()
    times = tree.find("t:Times", NS).attrib
    raw = []
    for row in tree.findall(".//t:UnitTestResult", NS):
        raw.append({"name": row.get("testName"), "outcome": row.get("outcome"),
                    "duration": row.get("duration"), "start": row.get("startTime"), "end": row.get("endTime"),
                    "message": row.findtext("t:Output/t:ErrorInfo/t:Message", default="", namespaces=NS),
                    "stack": row.findtext("t:Output/t:ErrorInfo/t:StackTrace", default="", namespaces=NS)})
    if any("ApiTest.InitializeAsync" in row["stack"] or "ApiTest.DisposeAsync" in row["stack"] for row in raw):
        raise ValueError("An environment/setup/cleanup failure exists: investigate Blocked tests before publishing a product-defect report")
    counters = tree.find(".//t:Counters", NS).attrib
    evidence = DOC / "evidence"
    evidence.mkdir(exist_ok=True)
    coverage_files = list(run.glob("*/coverage.cobertura.xml"))
    if len(coverage_files) != 1:
        raise ValueError(f"Expected one collector coverage attachment, got {coverage_files}")
    coverage = ET.parse(coverage_files[0]).getroot()
    shutil.copy2(trx, evidence / "tests.trx")
    shutil.copy2(coverage_files[0], evidence / "coverage.cobertura.xml")
    cases = json.loads((DOC / "cases.json").read_text(encoding="utf-8"))
    source_methods = {}
    for source in (ROOT / "tests/Wordition.Tests").rglob("*.cs"):
        if "obj" in source.parts or "bin" in source.parts:
            continue
        for line_number, line in enumerate(source.read_text(encoding="utf-8-sig").splitlines(), 1):
            match = re.search(r"public (?:async Task|void) (\w+)\(", line)
            if match:
                source_methods[match[1]] = ("../../" + source.relative_to(ROOT).as_posix(), line_number)
    assigned = set()
    for case in cases:
        case["priority"] = "H" if any(priority(r) == "H" for r in case["requirements"]) else "M"
        case.setdefault("level", "Integration")
        method = case["method"]
        matches = [(i, row) for i, row in enumerate(raw)
                   if re.search(r"\." + re.escape(method) + r"(?:\(|$)", row["name"])]
        if not matches:
            raise ValueError(f"No execution for {case['id']}: {method}")
        if assigned.intersection(i for i, _ in matches):
            raise ValueError("A TRX result was assigned twice")
        assigned.update(i for i, _ in matches)
        case["results"] = [row for _, row in matches]
        case["status"] = "Passed" if all(r["outcome"] == "Passed" for _, r in matches) else "Failed"
        # An infrastructure failure is not silently classified as a product defect.
        if case["status"] == "Failed" and not case.get("issue"):
            raise ValueError(f"Unexpected failure in {case['id']}; investigate before publishing")
        case["source"], case["line"] = source_methods[method]
    if len(assigned) != len(raw):
        raise ValueError(f"Unmapped execution results: {[r['name'] for i,r in enumerate(raw) if i not in assigned]}")
    snapshot = {"source": "tests.trx", "run": str(run.relative_to(ROOT)), "times": times,
                "trx_sha256": hashlib.sha256(trx.read_bytes()).hexdigest(), "counters": counters,
                "coverage": {k: coverage.get(k) for k in ["lines-covered", "lines-valid", "line-rate"]}, "cases": cases}
    (evidence / "execution.json").write_text(json.dumps(snapshot, ensure_ascii=False, indent=2), encoding="utf-8")
    write_cases(cases)
    write_matrix(cases)
    write_html(cases, snapshot)
    write_execution(cases, snapshot)
    print(json.dumps({"cases": len(cases), "case_statuses": dict(Counter(c["status"] for c in cases)),
                      "tests": counters, "coverage": snapshot["coverage"], "trx_sha256": snapshot["trx_sha256"]}, ensure_ascii=False))


def write_cases(cases):
    out = ["# Тест-кейсы Wordition API — задание 3", "",
           "55 самостоятельных описаний. Источник данных: [cases.json](cases.json); связь с чек-листом и FR — [матрица](traceability.md). Итоги сформированы из нового [tests.trx](evidence/tests.trx), а не выставлены вручную.", "",
           "Общие предусловия: код текущей версии собран; для Integration/Scenario доступна PostgreSQL с CREATE DATABASE; каждый вариант использует собственную временную БД и миграции. HTTP выполняется через WebApplicationFactory/TestServer, MyMemory — через транспортную заглушку. Для Unit PostgreSQL не нужна, зависимости заменены моками. Все пароли/ключи в описании — искусственные тестовые данные. Любой пользователь/объект создаётся внутри текущего случая, результаты других TC не используются.", "",
           "Для воспроизведения одного кейса: `dotnet test Wordition.sln --filter FullyQualifiedName~ИМЯ_МЕТОДА` (имя указано ниже). Ожидания нормативны и не заменяются фактическими дефектами. Если первое утверждение упало, последующие проверки этого варианта не считаются выполненными.", ""]
    for c in cases:
        out += [f"<a id=\"{c['id'].lower()}\"></a>", f"## {c['id']} — {c['title']}", "",
                f"- **Приоритет:** {c['priority']}. **Требования:** {', '.join(c['requirements'])}.",
                f"- **Модуль/подмодуль:** {MODULES[c['module']]} / {c['level']}.",
                f"- **Исходные данные:** {c['data']}",
                f"- **Исполнение:** `{c['method']}`; [исходный файл]({c['source']}).", "", "**Шаги:**", ""]
        out += [f"{i}. {step}" for i, step in enumerate(c['steps'], 1)]
        out += ["", "**Ожидаемый результат:** " + c["expected"], "",
                f"**Статус:** {c['status']}; вариантов: {len(c['results'])}. " +
                (f"Дефект: [{c['issue']}](defects.md#{c['issue'].lower()})." if c.get("issue") else "Все перечисленные варианты прошли."), "",
                "**Фактический результат:**", ""]
        for r in c["results"]:
            out.append(f"- `{r['name']}` — **{r['outcome']}**, {r['duration']}.")
            if r["message"]:
                out += ["", "```text", r["message"], "```", ""]
        out += ["", f"**Доказательства:** [скриншот модуля](evidence/screenshots/{c['module']}.png), [HTML-отчёт](evidence/report/{c['module']}.html), [TRX](evidence/tests.trx).", ""]
    (DOC / "test-cases.md").write_text("\n".join(out), encoding="utf-8")


def write_matrix(cases):
    lines = ["# Приоритеты и матрица трассировки", "",
             "Приоритеты требований установлены для плана ЛР3: H — основные операции, доступ и целостность; M — ввод/импорт/перевод как дополнительные возможности. Это дополнение к ЛР1, идентификаторы и нормативный смысл FR не меняются. Наличие связи означает покрытие проектирования, а не подтверждение всех подпунктов FR.", "",
             "Каждый пункт CL имеет позитивный P и негативный N вариант в [чек-листе](checklist.md). Не все проверки чек-листа автоматизированы; конкретный исполненный объём задан шагами TC. Поля JSON execution.json обеспечивают машинную связь TC → метод → варианты TRX.", "",
             "| Требование | Приоритет | Чек-лист | Тест-кейсы | Итог связанных кейсов |", "|---|---|---|---|---|"]
    for i in range(1, 28):
        req = f"FR-{i:02d}"
        linked = [c for c in cases if req in c["requirements"]]
        if not linked:
            raise ValueError("Uncovered requirement " + req)
        refs = ", ".join(f"[{c['id']}](test-cases.md#{c['id'].lower()})" for c in linked)
        status = "Есть Failed" if any(c['status'] == 'Failed' for c in linked) else "Связанные TC Passed"
        lines.append(f"| {req} | {priority(req)} | CL-{i:02d}-P / CL-{i:02d}-N | {refs} | {status} |")
    lines += ["", "## Нефункциональные требования", "",
              "| Требование | Кейсы / источник | Ограничение текущего прогона |", "|---|---|---|"]
    limits = {1: "Чужой перенос выявляет DEF-03; полного аудита безопасности нет.", 2: "Проверяются хеширование/claims/подпись; соответствие конкретной DB-cookie пары отдельно не утверждается.",
              3: "Проверяется Secure; отсутствие атрибута воспроизведено, полный набор атрибутов требует отдельного кейса.",
              4: "Чистые миграции проходят при подготовке integration. Реальный перезапуск — историческая ЛР1, сейчас не повторялся.",
              5: "Реальный триггер PostgreSQL воспроизводит частичное сохранение.", 6: "Сборка текущего решения проверена; отдельный OpenAPI smoke — историческая ЛР1.",
              7: "Текущая сборка выдаёт NU1903; эксплуатация уязвимостей не проверялась."}
    for i in range(1, 8):
        req = f"NFR-{i:02d}"
        ids = ", ".join(c['id'] for c in cases if req in c['requirements']) or "Сборка / подготовка БД; отчёт ЛР1"
        lines.append(f"| {req} | {ids} | {limits[i]} |")
    (DOC / "traceability.md").write_text("\n".join(lines)+"\n", encoding="utf-8")


def write_html(cases, snapshot):
    dest = DOC / "evidence/report"
    dest.mkdir(exist_ok=True)
    style = """body{font:16px Arial,sans-serif;color:#17283f;background:#f4f7fb;margin:0;padding:24px}main{max-width:1320px;margin:auto;background:white;padding:24px;border-radius:12px}h1{font-size:27px;margin:0 0 12px}p{line-height:1.45}small{color:#536278}table{border-collapse:collapse;width:100%;font-size:14px}td,th{padding:10px;text-align:left;border-bottom:1px solid #dae2eb;vertical-align:top}th{background:#eaf0f8}a{color:#165ea8}.Passed{color:#126b3b;font-weight:bold}.Failed{color:#b6212d;font-weight:bold}.cards{display:flex;gap:14px;margin:18px 0}.card{background:#eaf0f8;padding:16px;flex:1;border-radius:8px}.card b{display:block;font-size:27px}pre{white-space:pre-wrap;font-size:13px;background:#f8eaea;padding:12px}.note{border-left:4px solid #597fa8;padding-left:12px}h2{font-size:21px}footer{font-size:12px;margin-top:18px;color:#536278}summary{cursor:pointer}td:nth-child(1){white-space:nowrap}span.req{font-size:12px;color:#536278}details{margin:12px 0}code{overflow-wrap:anywhere}"""
    nav = ' · '.join(f'<a href="{k}.html">{html.escape(v)}</a>' for k,v in MODULES.items())
    for mod, label in MODULES.items():
        rows = [c for c in cases if c['module'] == mod]
        body = f'<h1>Wordition · ЛР3 · {label}</h1><p>Фактическое выполнение 31.10.2026 · источник: tests.trx · API test host + PostgreSQL; для Unit — моки.</p>'
        body += f'<p><a href="index.html">Общий итог</a> · {nav}</p><table><tr><th>TC / приоритет</th><th>Проверка и требования</th><th>Уровень</th><th>Статус</th><th>Варианты: Passed / Failed</th><th>Дефект</th></tr>'
        for c in rows:
            p = sum(r['outcome']=='Passed' for r in c['results']); f = len(c['results'])-p
            body += f'<tr><td>{c["id"]} · {c["priority"]}</td><td>{html.escape(c["title"])}<br><span class="req">{", ".join(c["requirements"])}</span></td><td>{c["level"]}</td><td class="{c["status"]}">{c["status"]}</td><td>{p} / {f}</td><td>{c.get("issue","—")}</td></tr>'
        body += '</table><p class="note">Каждый статус рассчитан по реальному TRX. Failed означает расхождение с требованием; после первого неуспешного Assert последующие проверки варианта не считаются выполненными. Полные данные и шаги — в test-cases.md.</p>'
        for c in rows:
            failures = [r for r in c['results'] if r['outcome']!='Passed']
            if failures:
                body += f'<details><summary>{c["id"]}: сообщение первого отказа · {c.get("issue", "")}</summary><pre>{html.escape(failures[0]["message"])}</pre></details>'
        write_page(dest/f'{mod}.html', label, body, style, snapshot)
    counts = Counter(c['status'] for c in cases)
    body = '<h1>Wordition API · результаты задания 3</h1><p>Новый полный прогон · 31.10.2026 · настоящая PostgreSQL · транспорт MyMemory заменён заглушкой</p>'
    body += '<div class="cards">'+''.join(f'<div class="card"><b>{n}</b>{html.escape(t)}</div>' for n,t in [(len(cases),'описанных тест-кейсов'),(counts['Passed'],'TC Passed'),(counts['Failed'],'TC Failed'),(snapshot['counters']['total'],'вариант автотестов')])+'</div>'
    body += f'<p>Автотесты: {snapshot["counters"]["passed"]} Passed / {snapshot["counters"]["failed"]} Failed / 0 пропусков. Выполнение TC: 100%. Успешность TC: {pct(counts["Passed"],len(cases))}. Покрытие FR кейсами: 27/27 = 100%.</p>'
    body += '<table><tr><th>Модуль</th><th>TC</th><th>Passed</th><th>Failed</th></tr>'
    for mod,label in MODULES.items():
        rows = [c for c in cases if c['module']==mod]
        body += f'<tr><td><a href="{mod}.html">{label}</a></td><td>{len(rows)}</td><td>{sum(c["status"]=="Passed" for c in rows)}</td><td>{sum(c["status"]=="Failed" for c in rows)}</td></tr>'
    body += '</table><p class="note"><b>Вывод:</b> учебный прогон завершён; приложение не соответствует критериям приёмки из-за открытых дефектов. Покрытие проектирования требований не означает их успешную приёмку.</p>'
    body += '<p>Доказательства: <a href="../tests.trx">tests.trx</a> · <a href="../execution.json">execution.json</a> · <a href="../coverage.cobertura.xml">coverage.cobertura.xml</a></p>'
    write_page(dest/'index.html', 'Общий итог', body, style, snapshot)


def write_page(path, title, body, style, snapshot):
    footer = f'<footer>Источник: tests.trx · начало {snapshot["times"]["start"]} · завершение {snapshot["times"]["finish"]}<br>SHA-256 TRX: {snapshot["trx_sha256"]}</footer>'
    path.write_text(f'<!doctype html><html lang="ru"><meta charset="utf-8"><title>Wordition ЛР3 — {title}</title><style>{style}</style><main>{body}{footer}</main></html>', encoding='utf-8')


def write_execution(cases, snapshot):
    counts = Counter(c['status'] for c in cases)
    fr = {f'FR-{i:02d}' for i in range(1,28)}
    high = {r for r in fr if priority(r)=='H'}
    linked = {r for c in cases for r in c['requirements'] if r in fr}
    allpass = {r for r in fr if all(c['status']=='Passed' for c in cases if r in c['requirements'])}
    cov = snapshot['coverage']
    out = ["# Отчёт выполнения задания 3", "", "## Условия и воспроизводимость", "",
           "Дата прогона: **31.10.2026**. Все статусы ниже получены разбором сохранённого TRX; если кейс параметризован, учитываются все его варианты. Это новый запуск, не копия результатов ЛР2.", "",
           f"Время из TRX: начало `{snapshot['times']['start']}`, окончание `{snapshot['times']['finish']}` (с часовым смещением источника). SHA-256: `{snapshot['trx_sha256']}`.", "",
           "Команда полного прогона:", "", "```powershell",
           "dotnet test Wordition.sln --settings tests/coverage.runsettings --collect \"XPlat Code Coverage\" --logger \"trx;LogFileName=tests.trx\" --results-directory TestResults/lab3-20261031 -m:1 --no-restore", "```", "",
           "Подключение берётся из WORDITION_TEST_POSTGRES либо User Secrets; значения не выводятся. API работает в WebApplicationFactory/TestServer, не в отдельно запущенном Kestrel. PostgreSQL настоящая, каждый integration/scenario-вариант использует отдельную БД; MyMemory — HTTP-транспортная заглушка. Unit не обращаются к БД. Скриншоты показывают отчёт реального прогона, а не интерфейс frontend и не ответы живого внешнего MyMemory.", "",
           "## Метрики", "", "| Показатель | Расчёт | Результат |", "|---|---|---|",
           f"| Успешность TC | {counts['Passed']} / ({counts['Passed']} + {counts['Failed']}) | {pct(counts['Passed'],len(cases))} |",
           f"| Выполнение TC | ({counts['Passed']} + {counts['Failed']}) / {len(cases)} | 100% |",
           f"| Покрытие FR кейсами | {len(linked)} / {len(fr)} | 100% |",
           f"| Покрытие H-FR кейсами | {len(linked & high)} / {len(high)} | 100% |",
           f"| FR с хотя бы одним выполненным TC | {len(linked)} / 27 | 100% |",
           f"| FR, у которых все связанные TC Passed | {len(allpass)} / 27 | {pct(len(allpass),27)} |",
           f"| Покрытие кода | {cov['lines-covered']} / {cov['lines-valid']} | {pct(int(cov['lines-covered']),int(cov['lines-valid']))} |",
           "| Устранение S1 (высокая важность) | 0 / 5 | 0% |",
           "| Устранение S2 (средняя важность) | 0 / 8 | 0% |",
           "| Устранение S3 (низкая важность) | 1 / 1 | 100% |",
           "| Устранение всех дефектов | 1 / 14 | 7,14% |", "",
           "Низкий DEF-14 исправлен документацией ещё в ЛР1. В текущей итерации исправлено **0** дефектов. Высокие: DEF-03/09/10/12/13; средние: DEF-01/02/04/05/06/07/08/11. Закрытие по обходному пути не засчитывается. DEF-09/13 не прогонялись как TC; их открытый статус сохраняется по реестру, предупреждения NU1903 дополнительно видны при текущей сборке.", "",
           "Процент FR со всеми связанными Passed — дополнительный показатель, а не полная приёмка FR: отдельные подпункты из раздела 2 плана ещё требуют расширения тестирования.", "",
           "## Раздельный учёт вариантов xUnit", "",
           f"Выполнено **{snapshot['counters']['total']}** вариантов: **{snapshot['counters']['passed']} Passed**, **{snapshot['counters']['failed']} Failed**, **0 пропущенных**. Описанных TC — 55. Сумма вариантов всех TC равна числу результатов TRX; один вариант не привязан к двум TC.", "",
           "## Статусы и доказательства", "", "| TC | Приоритет | Итог | Вариантов | Дефект | Скриншот / подробности |", "|---|---|---|---|---|---|"]
    for c in cases:
        out.append(f"| [{c['id']}](test-cases.md#{c['id'].lower()}) | {c['priority']} | {c['status']} | {len(c['results'])} | {c.get('issue','—')} | [PNG](evidence/screenshots/{c['module']}.png), [HTML](evidence/report/{c['module']}.html) |")
    out += ["", "## Вывод по критериям", "",
            "Учебный прогон завершён: 55/55 TC выполнены, Blocked/Not run нет, каждый Failed связан с зарегистрированным дефектом. Критерий приёмки приложения **не выполнен**: есть Failed и открытые дефекты S1/S2. Дефекты не исправлялись, ожидания тестов не ослаблялись. Высокое покрытие кода не отменяет эти отказы.", "",
            "## Материалы", "", "![Итоги нового прогона](evidence/screenshots/summary.png)", "",
            "- [Общий HTML-отчёт](evidence/report/index.html) и [галерея восьми скриншотов](evidence/README.md).",
            "- [TRX](evidence/tests.trx): отдельные параметры, длительности, ошибки/стек.", "- [execution.json](evidence/execution.json): TC, методы и все фактические варианты.",
            "- [coverage.cobertura.xml](evidence/coverage.cobertura.xml): измерение покрытия кода.", "- [Журнал сборки](evidence/build.log): результат текущей сборки/предупреждения.",
            "- [Дефекты](defects.md): важность, срочность, воспроизведение, симптомы и обходы.", "",
            "Для повторного формирования текстов/HTML из нового запуска: `python scripts/lab3-report.py --results TestResults/НОВЫЙ_ПРОГОН`. Скриншоты нужно снять заново после обновления отчёта; генератор их не рисует и не выдаёт старые изображения за новые."]
    (DOC/'execution.md').write_text('\n'.join(out)+'\n', encoding='utf-8')


if __name__ == '__main__':
    main()
