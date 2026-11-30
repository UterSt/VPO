"""Analyze actual Locust CSV/JSON and draw response-time versus concurrency graphs."""
import csv
import json
import os
import statistics
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
os.environ.setdefault('MPLCONFIGDIR',str(ROOT/'TestResults/matplotlib'))
deps=ROOT/'TestResults/python-load'
if deps.exists():
    import site
    site.addsitedir(str(deps))
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt

OUT=ROOT/'docs/lab5/evidence/load'

def data(path):return json.loads(path.read_text(encoding='utf-8'))
def aggregate(phase):
    rows=list(csv.DictReader((OUT/(phase+'_stats.csv')).open(encoding='utf-8-sig')))
    row=next(r for r in rows if r['Name']=='Aggregated')
    samples=data(OUT/(phase+'-samples.json'))
    # Older captures stored request deltas in rps; normalize by actual elapsed time.
    for i in range(len(samples['samples'])-1,0,-1):
        sample=samples['samples'][i]
        if 'sample_interval_s' not in sample:
            interval=sample['seconds']-samples['samples'][i-1]['seconds']
            sample['rps']=sample['rps']/interval if interval else 0
    if samples.get('setup_errors'):raise ValueError('VU setup errors invalidate target concurrency: '+phase)
    if int(row['Request Count'])==0:raise ValueError('No measured requests: '+phase)
    return {'phase':phase,'requests':int(row['Request Count']),'failures':int(row['Failure Count']),
            'rps':float(row['Requests/s']),'mean_ms':float(row['Average Response Time']),
            'p50_ms':float(row['50%']),'p95_ms':float(row['95%']),'p99_ms':float(row['99%']),
            'failure_rate':int(row['Failure Count'])/int(row['Request Count']),
            'max_users':max(s['users'] for s in samples['samples']),
            'max_ready_users':max(s.get('ready_users',0) for s in samples['samples']),
            'samples':samples['samples'],'stop_reason':samples.get('stop_reason')}

phases=[aggregate(p) for p in ['baseline','target','stress']]
stress=phases[-1]
steady=[s for s in stress['samples'] if not s['recovery'] and s['seconds']>=10 and s['rps']>0]
recovery=[s for s in stress['samples'] if s['recovery']]
threshold=[]
for i in range(14,len(steady)):
    window=steady[i-14:i+1]
    if all(s['p95_ms']>500 or s['error_rate']>=0.01 for s in window):
        threshold=window;break
degradation=None
if threshold:
    degradation={'ready_users':threshold[0]['ready_users'],'users':threshold[0]['users'],
                 'seconds':threshold[0]['seconds'],'p95_ms':threshold[0]['p95_ms'],
                 'host_cpu_percent':statistics.mean(s['host_cpu_percent'] for s in threshold),
                 'api_cpu_percent':statistics.mean(s['api_cpu_percent'] for s in threshold)}
at_twenty=next((s for s in recovery if s['users']<=20),None)
good_recovery=None
if at_twenty:
    # Require five consecutive healthy observations, not a single lucky sample.
    candidates=[s for s in recovery if s['seconds']>=at_twenty['seconds'] and s['rps']>0]
    for i in range(4,len(candidates)):
        window=candidates[i-4:i+1]
        if all(s['p95_ms']<=500 and s['error_rate']<0.01 for s in window):
            good_recovery={'delay_s':round(window[-1]['seconds']-at_twenty['seconds'],2),
                           'p95_ms':max(s['p95_ms'] for s in window),'users':window[-1]['users']};break
control=data(OUT/'recovery-control.json')
generator_cpu_warning='CPU usage above 90%' in (OUT/'stress.log').read_text(encoding='utf-8',errors='replace')
summary={'runs':[{k:v for k,v in p.items() if k!='samples'} for p in phases],
         'degradation':degradation,'recovery':good_recovery,'control_unchanged':control['unchanged'],
         'target_passed':phases[1]['p95_ms']<=500 and phases[1]['failure_rate']<.01,
         'recovery_observed':bool(good_recovery and good_recovery['delay_s']<=30 and control['unchanged']),
         'recovery_passed':bool(degradation and good_recovery and good_recovery['delay_s']<=30 and control['unchanged']),
         'generator_cpu_warning':generator_cpu_warning,
         'limitations':'API, PostgreSQL and generator share one host; prepare separate-host confirmation before capacity claims.'}
(OUT/'summary.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf-8')

fig,ax=plt.subplots(figsize=(9,5.5),layout='constrained')
ax.scatter([s['ready_users'] for s in steady],[s['p95_ms'] for s in steady],s=18,alpha=.4,label='Stress: 10-second p95 windows')
if not steady:
    ax.text(.04,.9,'Stress stopped before steady-state measurements\n(host memory safety limit)',transform=ax.transAxes,fontsize=10,va='top')
for p,color in zip(phases[:2],['#23633d','#1b4f8a']):
    ax.scatter([p['max_ready_users']],[p['p95_ms']],s=90,color=color,label=p['phase']+' aggregate p95',zorder=4)
ax.axhline(500,color='#a92525',linestyle='--',label='Educational criterion: 500 ms')
if degradation:
    ax.axvline(degradation['ready_users'],color='#8a541b',linestyle=':',label='First sustained degradation window')
ax.set(xlabel='Concurrent VUs with completed setup',ylabel='Response time p95, ms',title='Wordition API: response time versus measured concurrency')
ax.grid(alpha=.25);ax.legend(fontsize=8);fig.savefig(OUT/'response-vs-users.png',dpi=180);plt.close(fig)

fig,axes=plt.subplots(4,1,figsize=(10,9),sharex=True,layout='constrained')
samples=stress['samples'];x=[s['seconds'] for s in samples]
axes[0].plot(x,[s['users'] for s in samples],label='started VUs');axes[0].plot(x,[s['ready_users'] for s in samples],label='ready VUs');axes[0].set_ylabel('Users');axes[0].legend()
axes[1].plot(x,[s['p95_ms'] for s in samples],label='p95');axes[1].axhline(500,color='red',linestyle='--');axes[1].set_ylabel('p95, ms')
axes[2].plot(x,[s['rps'] for s in samples],label='RPS');axes[2].set_ylabel('Requests / second')
axes[3].plot(x,[s['host_cpu_percent'] for s in samples],label='Host CPU %');axes[3].set(xlabel='Elapsed time, seconds',ylabel='Host CPU %')
if recovery:
    for a in axes:a.axvline(recovery[0]['seconds'],color='green',linestyle=':',label='Load reduction');a.grid(alpha=.2)
fig.savefig(OUT/'stress-and-recovery.png',dpi=180);plt.close(fig)

lines=['# Результаты нагрузочного тестирования','', 'Дата итогового прогона: 30.11.2026.', '',
       'Показатели рассчитаны из настоящих Locust CSV/JSON. Точные времена запуска и версии находятся в логах; план и критерии — [load-plan.md](load-plan.md). Стенд и генератор на одном компьютере: эти числа не являются паспортной пропускной способностью отдельного production-сервера.','',
       '| Прогон | Начатых / подготовленных VU (макс.) | Запросов | RPS | p50, мс | p95, мс | p99, мс | Ошибки |','|---|---|---|---|---|---|---|---|']
for p in phases:
    lines.append(f"| {p['phase']} | {p['max_users']} / {p['max_ready_users']} | {p['requests']} | {p['rps']:.2f} | {p['p50_ms']:.1f} | {p['p95_ms']:.1f} | {p['p99_ms']:.1f} | {p['failures']} ({p['failure_rate']*100:.3f}%) |")
lines+=['', 'После первых 10 с прогрева, при полном числе подготовленных VU:']
for p in phases[:2]:
    warm=[s['p95_ms'] for s in p['samples'] if s['seconds']>=10 and s['ready_users']==p['max_ready_users'] and s['rps']>0 and s['p95_ms']>0]
    if warm:
        lines.append(f"- {p['phase']}: диапазон наблюдаемого p95 по скользящему окну {min(warm):.0f}–{max(warm):.0f} мс ({len(warm)} наблюдений). Это не общий перцентиль объединённых запросов.")
lines+=['','Агрегаты выше включают набор нагрузки/прогрев. График стресса использует посекундные наблюдения текущего p95 по примерно 10-секундному окну Locust; их нельзя выдавать за независимый полный p95 каждого отдельного числа VU. Подготовительные запросы не входят в RPS, но потребляют ресурсы во время набора.','',
        f"Критерий ожидаемых 20 VU: **{'выполнен' if summary['target_passed'] else 'не выполнен'}**. Ошибки подготовки всех завершённых прогонов: 0.",
        '', '## Точка деградации','']
if degradation:
    lines.append(f"Первое окно с 15 последовательными нарушениями p95/доли ошибок начинается около **{degradation['ready_users']} подготовленных VU** ({degradation['users']} начатых); p95={degradation['p95_ms']:.0f} мс. Это наблюдаемая граница данного эксперимента, не точный предел сервера. Средний CPU хоста в окне {degradation['host_cpu_percent']:.1f}%, CPU процесса API {degradation['api_cpu_percent']:.1f}% (процессный показатель может превышать 100% при нескольких ядрах).")
else:
    lines.append('Устойчивое нарушение заданных критериев в доступном диапазоне не найдено. Точка деградации вне измеренного диапазона не назначается выдуманным значением.')
    lines.append('Пункты 2–3 задания 5 выполнены частично: стресс-попытка и графики сохранены, но довести API до деградации и определить её точку не удалось. Память хоста уже в начале набора достигала защитного порога; нужен повтор на освобождённом хосте либо с отдельным генератором. Снижать защитный порог ради результата не требуется.')
lines += [f"Причина завершения стресс-набора: {stress['stop_reason']}.",'',
          '![Время отклика от пользователей](evidence/load/response-vs-users.png)','',
          '## Восстановление','',
          (f"После фактического снижения до 20 VU допустимые метрики подтверждены за **{good_recovery['delay_s']:.2f} с**; максимальный p95 в подтверждающем окне — {good_recovery['p95_ms']:.0f} мс." if good_recovery else 'После снижения до 20 VU допустимые метрики не подтверждены.'),
          f"Контрольная карточка: HTTP {control['http']}, поля {'не изменены' if control['unchanged'] else 'изменились'}. Итог NFR-09: **{'выполнен' if summary['recovery_passed'] else 'не подтверждён/не выполнен'}**.",'',
          ('Пять последовательных допустимых наблюдений после достижения ≤20 VU подтверждены.' if good_recovery else 'Пять последовательных допустимых наблюдений после достижения ≤20 VU не подтверждены; причина видна в посекундных измерениях.'), '',
          '![Стресс и восстановление](evidence/load/stress-and-recovery.png)','',
          '## Гипотеза об узком месте и ограничения','',
          f"Предупреждение Locust о CPU генератора выше 90%: {'зафиксировано' if generator_cpu_warning else 'не зафиксировано'}. Совмещение API, PostgreSQL и генератора на одном хосте ограничивает вывод о независимой мощности сервера.", '',
          'Во время набора каждый новый VU выполняет регистрацию/PasswordHasher, вход и записи БД. Гипотеза: конкуренция за CPU общего хоста при подготовке пользователей и обработке HTTP/SQL увеличивает очереди. В stress.log отдельно проверить предупреждения Locust о CPU генератора: при их наличии рост latency нельзя приписать только API. Review выполняет несколько SQL-операций; DEF-12 (нет общей транзакции) не доказывает причину замедления. Для уточнения нужны отдельный генератор, CPU trace API, pg_stat_statements/EXPLAIN ANALYZE и ожидания Npgsql pool. Нехватка пула/индексов без этих измерений остаётся гипотезой.',
          '', 'Исходные данные: [summary.json](evidence/load/summary.json), `*_stats.csv`, `*_stats_history.csv`, `*_failures.csv`, `*-samples.json`, HTML Locust и логи в [evidence/load](evidence/load). Exit code инструмента сохранён отдельно; неуспешный запрос не скрывается.']
(ROOT/'docs/lab5/load-results.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
print(json.dumps({k:v for k,v in summary.items() if k!='runs'},ensure_ascii=False))
