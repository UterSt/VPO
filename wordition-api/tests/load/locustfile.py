"""Real HTTP load against an isolated Wordition API; setup is outside request statistics."""
import json
import os
import random
import time
import uuid
from pathlib import Path

import gevent
import psutil
import requests
from locust import HttpUser, LoadTestShape, between, events, task

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = Path(os.environ.get("WORDITION_LOAD_OUTPUT", ROOT / "TestResults/load"))
OUTPUT.mkdir(parents=True, exist_ok=True)
PHASE = os.environ.get("WORDITION_LOAD_PHASE", "baseline")
SAMPLES = []
ENVIRONMENT = None
STOP = False
ACTIVE = 0
SETUP_FAILURES = 0
SERVER_PID = json.loads((ROOT / "TestResults/lab45-session/session.json").read_text())["apiPid"]
SERVER = psutil.Process(SERVER_PID)
SERVER.cpu_percent()
psutil.cpu_percent()


class Student(HttpUser):
    wait_time = between(0.5, 1.5)

    def on_start(self):
        global ACTIVE
        name = "load" + uuid.uuid4().hex[:14]
        self.setup_ok = False
        # Isolated user per VU; never reuse another test's objects.
        with requests.Session() as setup:
            setup.headers["Content-Type"] = "application/json"
            r = setup.post(self.host + "/api/v1/auth/register", json={"login": name, "password": "LoadPassword123!", "email": {"value": name + "@example.test"}}, timeout=30)
            r.raise_for_status()
            r = setup.post(self.host + "/api/v1/auth/login", json={"login": name, "password": "LoadPassword123!"}, timeout=30)
            r.raise_for_status()
            token = r.text.strip('"')
            setup.headers["Authorization"] = "Bearer " + token
            r = setup.post(self.host + "/api/v1/decks", json={"name": "Load deck"}, timeout=30)
            r.raise_for_status()
            self.deck = r.json()
            self.cards = []
            for i in range(3):
                r = setup.post(self.host + "/api/v1/cards", json={"deckId": self.deck, "word": "hello" + str(i), "translation": "привет", "sourceLanguage": 1, "translationLanguage": 0}, timeout=30)
                r.raise_for_status()
                self.cards.append(r.json()["id"])
        self.client.headers["Authorization"] = "Bearer " + token
        self.setup_ok = True
        ACTIVE += 1

    def on_stop(self):
        global ACTIVE
        if self.setup_ok:
            ACTIVE -= 1

    @task(4)
    def cards(self):
        with self.client.get("/api/v1/cards", name="GET cards", catch_response=True) as r:
            if r.status_code != 200 or not isinstance(r.json(), list): r.failure("Card list contract failed")

    @task(2)
    def texts(self):
        self.client.get("/api/v1/texts/all", name="GET texts")

    @task(2)
    def card(self):
        self.client.get("/api/v1/cards/" + random.choice(self.cards), name="GET card/{id}")

    @task(2)
    def due(self):
        self.client.get(f"/api/v1/decks/{self.deck}/cards/due", name="GET deck/{id}/due")

    @task(1)
    def review(self):
        self.client.put(f"/api/v1/cards/{self.cards[0]}/review", name="PUT card/{id}/review", json={"rating": 3, "reviewDuration": 100})

    @task(1)
    def text_write(self):
        with self.client.post("/api/v1/texts", name="POST text", data={"Title": "Load text", "Text": "Hello world!", "Language": "1", "IsPublic": "false"}, catch_response=True) as r:
            if r.status_code != 201:
                r.failure("Text creation contract failed")
                return
            identity = r.json()["id"]
        self.client.delete("/api/v1/texts/" + identity, name="DELETE text/{id}")


class StressShape(LoadTestShape):
    stages = [(30, 50), (65, 100), (105, 200), (150, 400), (215, 800), (300, 1200)]
    recovery_started = None
    recovery_at_target = None
    degraded_samples = 0
    stop_reason = None

    def tick(self):
        if PHASE != "stress":
            return None
        elapsed = self.get_run_time()
        if self.recovery_started is not None:
            if self.get_current_user_count() <= 20 and self.recovery_at_target is None:
                self.recovery_at_target = elapsed
            if self.recovery_at_target is not None and elapsed - self.recovery_at_target >= 40:
                return None
            return 20, 20
        if SAMPLES:
            last = SAMPLES[-1]
            degraded = last["p95_ms"] > 500 or last["error_rate"] >= 0.01
            self.degraded_samples = self.degraded_samples + 1 if degraded else 0
            resource_stop = last["memory_percent"] >= 85
            if self.degraded_samples >= 15 or resource_stop:
                self.stop_reason = "p95/error criterion sustained for 15s" if not resource_stop else "host memory safety limit 85%"
                self.recovery_started = elapsed
                return 20, 20
        for until, users in self.stages:
            if elapsed < until:
                return users, 20
        self.stop_reason = "bounded maximum of 1200 users reached; no crash is fabricated"
        self.recovery_started = elapsed
        return 20, 20


def sample_loop(environment):
    start = time.monotonic()
    previous_sample = start
    last_requests = last_failures = 0
    while not STOP:
        stats = environment.stats.total
        requests_now, failures_now = stats.num_requests, stats.num_failures
        observed_at = time.monotonic()
        interval = observed_at - previous_sample
        delta = requests_now - last_requests
        errors = failures_now - last_failures
        runner = environment.runner
        shape = getattr(environment, "shape_class", None)
        SAMPLES.append({"seconds": round(observed_at-start, 2), "phase": PHASE,
                        "users": runner.user_count if runner else 0, "ready_users": ACTIVE,
                        "rps": delta / interval if interval else 0, "sample_interval_s": interval,
                        "errors": errors, "error_rate": errors / delta if delta else 0,
                        "p95_ms": stats.get_current_response_time_percentile(0.95) or 0,
                        "p50_ms": stats.get_current_response_time_percentile(0.5) or 0,
                        "api_cpu_percent": SERVER.cpu_percent(), "host_cpu_percent": psutil.cpu_percent(),
                        "memory_percent": psutil.virtual_memory().percent,
                        "recovery": bool(shape and shape.recovery_started is not None)})
        last_requests, last_failures = requests_now, failures_now
        previous_sample = observed_at
        gevent.sleep(1)


@events.init.add_listener
def initialized(environment, **kwargs):
    global ENVIRONMENT
    ENVIRONMENT = environment


@events.test_start.add_listener
def started(environment, **kwargs):
    global STOP
    STOP = False
    gevent.spawn(sample_loop, environment)


@events.test_stop.add_listener
def stopped(environment, **kwargs):
    global STOP
    STOP = True
    shape = getattr(environment, "shape_class", None)
    (OUTPUT / f"{PHASE}-samples.json").write_text(json.dumps({"phase": PHASE, "samples": SAMPLES,
       "stop_reason": shape.stop_reason if shape else None,
       "recovery_at_target_s": shape.recovery_at_target if shape else None,
       "setup_errors": SETUP_FAILURES,
       "note": "setup HTTP is outside Locust request statistics; host and generator share one computer"}, indent=2), encoding="utf-8")


if PHASE != "stress":
    # Prevent Locust auto-discovery of the shape for fixed-size runs.
    del StressShape


@events.user_error.add_listener
def user_failed(user_instance, exception, tb, **kwargs):
    global SETUP_FAILURES
    if not getattr(user_instance, "setup_ok", False):
        SETUP_FAILURES += 1
