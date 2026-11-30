"""Run bounded baseline, expected-load, stress and recovery tests sequentially."""
import os
import subprocess
import sys
import csv
import json
import site
import argparse
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "docs/lab5/evidence/load"
OUT.mkdir(parents=True, exist_ok=True)
PROGRESS = ROOT / 'TestResults/load-progress.txt'
PROGRESS.parent.mkdir(parents=True, exist_ok=True)
deps = ROOT / "TestResults/python-load"
if deps.exists():
    site.addsitedir(str(deps))
import requests
from uuid import uuid4

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--stress-only', action='store_true', help='Retain baseline/target and repeat stress with its own recovery control.')
options = parser.parse_args()

control_client = requests.Session()
control_login = 'probe' + uuid4().hex[:12]
base_url = 'http://127.0.0.1:5099'
response = control_client.post(base_url+'/api/v1/auth/register', json={'login':control_login,'password':'LoadPassword123!','email':{'value':control_login+'@example.test'}},timeout=15)
response.raise_for_status()
response = control_client.post(base_url+'/api/v1/auth/login',json={'login':control_login,'password':'LoadPassword123!'},timeout=15)
response.raise_for_status()
control_client.headers['Authorization']='Bearer '+response.text.strip('"')
response = control_client.post(base_url+'/api/v1/decks',json={'name':'Recovery control'},timeout=15)
response.raise_for_status()
response = control_client.post(base_url+'/api/v1/cards',json={'deckId':response.json(),'word':'control','translation':'контроль','sourceLanguage':1,'translationLanguage':0},timeout=15)
response.raise_for_status()
control_id=response.json()['id']
control_before=control_client.get(base_url+'/api/v1/cards/'+control_id,timeout=15).json()
bootstrap = "import site,runpy; site.addsitedir(" + repr(str(deps)) + "); runpy.run_module('locust',run_name='__main__')"
phases = [("stress", None, None)] if options.stress_only else [("baseline", 1, "35s"), ("target", 20, "60s"), ("stress", None, None)]
for phase, users, duration in phases:
    environment = os.environ.copy()
    environment["WORDITION_LOAD_PHASE"] = phase
    environment["WORDITION_LOAD_OUTPUT"] = str(OUT)
    command = [sys.executable, "-c", bootstrap, "-f", str(ROOT/"tests/load/locustfile.py"), "--headless", "--host", "http://127.0.0.1:5099",
               "--csv", str(OUT/phase), "--csv-full-history", "--html", str(OUT/(phase+".html")), "--only-summary", "--stop-timeout", "10"]
    if users:
        command += ["--users", str(users), "--spawn-rate", "5", "--run-time", duration]
    PROGRESS.write_text("Running " + phase, encoding="utf-8")
    with (OUT/(phase+".log")).open('w',encoding='utf-8') as log:
        result = subprocess.run(command, cwd=ROOT, env=environment, stdout=log, stderr=subprocess.STDOUT)
    print(phase, "exit", result.returncode, flush=True)
    stats_path = OUT / (phase + '_stats.csv')
    samples_path = OUT / (phase + '-samples.json')
    measured = list(csv.DictReader(stats_path.open(encoding='utf-8'))) if stats_path.exists() else []
    valid_run = measured and int(measured[-1]['Request Count']) > 0 and samples_path.exists()
    setup_failed = json.loads(samples_path.read_text(encoding='utf-8')).get('setup_errors', 0) if samples_path.exists() else 1
    (OUT/(phase+'-exit.json')).write_text(json.dumps({'exit_code':result.returncode,'valid_measurement':bool(valid_run),'setup_errors':setup_failed}),encoding='utf-8')
    # Exit 1 can be a real failed request: retain it and continue to stress/recovery.
    if result.returncode not in (0, 1) or not valid_run or setup_failed:
        PROGRESS.write_text("Stopped after error: " + phase, encoding="utf-8")
        sys.exit(result.returncode or 2)
control_response=control_client.get(base_url+'/api/v1/cards/'+control_id,timeout=15)
control_after=control_response.json() if control_response.status_code==200 else None
(OUT/'recovery-control.json').write_text(json.dumps({'http':control_response.status_code,'before':control_before,'after':control_after,'unchanged':control_before==control_after},ensure_ascii=False,indent=2),encoding='utf-8')
PROGRESS.write_text("Completed " + ', '.join(phase for phase, _, _ in phases) + ' and recovery', encoding="utf-8")
