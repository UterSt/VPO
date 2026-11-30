"""Trace requirements to case definitions, actual evidence and defect IDs."""
import json
import re
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'docs/lab5'
def read(p):return json.loads(p.read_text(encoding='utf-8'))
requirements=[]
for line in (ROOT/'docs/requirements.md').read_text(encoding='utf-8').splitlines():
    m=re.match(r'\| (?:<a[^>]+></a>)?((?:BR|UR|FR|NFR)-\d{2})(?: / UC-\d{2})? \| (.*?) \|',line)
    if m:requirements.append({'id':m[1],'text':m[2]})
assert len(requirements)==49,len(requirements)
cases=[]
for c in read(ROOT/'docs/lab3/evidence/execution.json')['cases']:
    cases.append({'id':c['id'],'reqs':c['requirements'],'status':c['status'],'evidence':'../lab3/test-cases.md#'+c['id'].lower(),'kind':'TC'})
for c in read(ROOT/'docs/lab4/evidence/api-summary.json')['cases']:
    cases.append({'id':c['id'],'reqs':c['requirements'],'status':c['status'],'evidence':'../lab4/api-report.md','kind':'API'})
for c in read(ROOT/'docs/lab4/evidence/ui-summary.json')['cases']:
    cases.append({'id':c['id']+'/'+c['project'],'reqs':c['requirements'],'status':c['status'],'evidence':'../lab4/compatibility.md','kind':'UI'})
load=read(OUT/'evidence/load/summary.json')
security=read(ROOT/'docs/lab4/evidence/security.json')
cases += [
 {'id':'LOAD-01','reqs':['NFR-08'],'status':'Measured','evidence':'load-results.md','kind':'LOAD'},
 {'id':'LOAD-02','reqs':['NFR-08'],'status':'Passed' if load['target_passed'] else 'Failed','evidence':'load-results.md','kind':'LOAD'},
 {'id':'LOAD-03','reqs':['NFR-08','NFR-09'],'status':'Measured' if load['degradation'] else 'Limited','evidence':'load-results.md','kind':'LOAD'},
 {'id':'LOAD-04','reqs':['NFR-09'],'status':'Passed' if load['recovery_passed'] else 'Unconfirmed','evidence':'load-results.md','kind':'LOAD'},
 {'id':'SEC-04','reqs':['NFR-10'],'status':'Passed' if security['audit_records']>0 and security['audit_without_credentials'] else 'Failed','evidence':'../lab4/security.md','kind':'SEC'},
]
# Explicit links to business/user goals. They do not turn separate API tests into one E2E.
goals={
 'BR-01':['TC-24','TC-42','TC-34','TC-38'],'BR-02':['TC-14','TC-30','TC-32'],'BR-03':['TC-34','TC-36','TC-38'],
 'UR-01':['TC-01','TC-02','TC-55'],'UR-02':['TC-04','TC-06'],'UR-03':[f'TC-{i:02}' for i in range(17,27)],
 'UR-04':['TC-42','TC-43','TC-44','TC-45'],'UR-05':['TC-12','TC-13','TC-14','TC-16'],
 'UR-06':[f'TC-{i:02}' for i in range(27,36)],'UR-07':['TC-33','TC-36','TC-37','TC-38','TC-40'],'UR-08':['TC-14','TC-28','TC-30','TC-32']}
for req,ids in goals.items():
    for c in cases:
        if c['id'] in ids:c['reqs']=list(dict.fromkeys(c['reqs']+[req]))
defects={
 'DEF-01':['UR-03','FR-11'],'DEF-02':['BR-01','UR-03','FR-13'],
 'DEF-03':['BR-02','UR-06','UR-08','FR-08','FR-20','NFR-01'],
 'DEF-04':['UR-07','FR-22','FR-24','FR-27'],'DEF-05':['UR-05','FR-07'],
 'DEF-06':['UR-03','UR-06','FR-12','FR-16','FR-27'],'DEF-07':['UR-04','FR-26','FR-27'],
 'DEF-08':['UR-04','FR-25'],'DEF-09':['NFR-04','NFR-06'],'DEF-10':['NFR-03'],
 'DEF-11':['FR-02'],'DEF-12':['NFR-05','FR-24'],'DEF-13':['NFR-07'],'DEF-14':['NFR-06'],
 'DEF-15':['FR-18','FR-19','FR-23','NFR-11'],'DEF-16':['FR-10','FR-15','NFR-11'],
 'DEF-17':['FR-16','NFR-11'],'DEF-18':['NFR-11'],'DEF-19':['NFR-11']}
static_work={'NFR-04':'V11, историческая проверка миграций/перезапуска ЛР1; новые чистые БД как подготовка тестов',
             'NFR-06':'STA-01, сборка; V14 OpenAPI из ЛР1',
             'NFR-07':'STA-02, предупреждения аудита NuGet в сборке (DEF-13)'}
rows=[]
for r in requirements:
    linked=[c for c in cases if r['id'] in c['reqs']]
    issue=[d for d,reqs in defects.items() if r['id'] in reqs]
    opened=[d for d in issue if d!='DEF-14']
    coverage='Есть формальный TC' if linked else 'БЕЗ ФОРМАЛЬНОГО TC'
    rows.append({**r,'cases':linked,'coverage':coverage,'work':static_work.get(r['id'],''),'defects':issue,'open_defects':len(opened)})
covered=sum(bool(r['cases']) for r in rows)
uncovered=[r['id'] for r in rows if not r['cases']]
orphans=[c for c in cases if not c['reqs']]
assert all(req in {r['id'] for r in requirements} for c in cases for req in c['reqs'])
subchecks=[
 {'test':'TC-53, вариант неизвестного Language=99 → "99"','problem':'SRS FR-25 определяет ru/en, но не контракт fallback для неизвестного enum.','decision':'Техническая проверка существующего helper. Уточнить внутренний контракт или не считать этот вариант приёмкой FR-25.'},
 {'test':'TC-48, UpdateAsync/DeleteAsync пользователя и каскад refresh при удалении User','problem':'В пользовательской SRS нет операции изменения/удаления учётной записи через API.','decision':'Оставить как техническую проверку репозитория; не выдавать за покрытие отсутствующей пользовательской функции.'},
]
lines=['# Общая матрица трассируемости заданий 1–5','',
       f"Область: **{len(rows)} требований** = 3 BR + 8 UR + 27 FR + 11 NFR (NFR-08–11 добавлены в работе 4/5). Формальные кейсы связаны с **{covered}/{len(rows)} = {100*covered/len(rows):.2f}%** требований. Для FR отдельно 27/27 = 100%. Это покрытие проектирования, не процент успешной приёмки всех условий.",
       '', 'Единицы источников: TC — описания ЛР3 и связанные варианты xUnit; API — Postman; UI/browser — вариант Playwright; LOAD — нагрузочный кейс; SEC-04 — описанная проверка журналирования. Старые даты доказательств сохраняются: ЛР1/2/3 не выдаются за новый полный прогон. Реализованная часть BR-01 связана с отдельными этапами сценария, а не заявлена одним полным frontend E2E.',
       '', '| Требование | Связанные тест-кейсы | Другая выполненная работа | Дефекты | Покрытие |', '|---|---|---|---|---|']
for r in rows:
    ids=', '.join(f"[{c['id']}]({c['evidence']})" for c in r['cases']) or '**НЕТ**'
    lines.append(f"| {r['id']} | {ids} | {r['work'] or 'См. результаты связанных кейсов'} | {', '.join(r['defects']) or '—'} | {r['coverage']} |")
lines+=['','## Требования без формальных кейсов','',
        '**'+', '.join(uncovered)+'**. Для них есть работа/историческая верификация, но нет отдельного формального TC в принятом реестре. Эти строки не исключены из знаменателя ради повышения процента. Следующий шаг: отдельные кейсы перезапуска/сохранности, OpenAPI/сборки и dependency-audit с атрибутами TC.',
        '', '## Тесты без требований','',
        f"Целиком не связанных кейсов: {len(orphans)}. Однако наличие метки не доказывает соответствие каждого вложенного Assert: найдены два частично не специфицированных фрагмента.",'']
for x in subchecks:lines += ['- **'+x['test']+'**: '+x['problem']+' '+x['decision']]
lines+=['','## Зоны высокого риска','',
        'Считаются уникальные открытые DEF, а не число упавших браузерных вариантов или повторных прогонов. Исправленный DEF-14 не увеличивает текущий риск. Частота ошибок и бизнес-влияние оцениваются дополнительно; большой NFR может накапливать больше дефектов из-за широкого объёма.','',
        '| Требование | Открытых дефектов | ID |','|---|---|---|']
for r in sorted(rows,key=lambda x:(-x['open_defects'],x['id'])):
    if r['open_defects']<2:continue
    lines.append(f"| {r['id']} | {r['open_defects']} | {', '.join(d for d in r['defects'] if d!='DEF-14')} |")
lines+=['','Приоритет регрессии: владение и перенос карточек (DEF-03), атомарность review (DEF-12), валидация/ошибки FR-27 и совместимость клиента с API. Нагрузочная деградация за пределами целевых 20 VU сама по себе не объявляется нарушением NFR-08.']
(OUT/'traceability.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
print(covered,'/',len(rows),'requirements with formal cases; without:',uncovered)
