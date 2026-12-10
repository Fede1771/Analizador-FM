"""Memory-bounded, snapshot-scoped planning results and shared computations."""
from collections import OrderedDict
from concurrent.futures import Future
import json
import threading

from fm_app.solver_support import SolverFailure


class SnapshotChanged(ValueError):
    pass


class PlanningCache:
    def __init__(self, max_entries=32, max_bytes=4*1024*1024, max_in_flight=4):
        self.max_entries, self.max_bytes, self.max_in_flight = max_entries, max_bytes, max_in_flight
        self._lock = threading.RLock()
        self._scope = None
        self._generation = 0
        self._entries = OrderedDict()
        self._flights = {}
        self._bytes = 0
        self._hits = self._shared = self._computations = self._evictions = 0

    def reset(self, data):
        with self._lock:
            self._scope = data
            self._generation += 1
            self._entries.clear()
            self._bytes = 0
            # Old computations keep their slots until they finish. They cannot repopulate this generation.

    def snapshot(self):
        with self._lock:
            return dict(entries=len(self._entries), bytes=self._bytes, max_bytes=self.max_bytes,
                        max_entries=self.max_entries, in_flight=len(self._flights),
                        hits=self._hits, shared=self._shared, computations=self._computations, evictions=self._evictions)

    def run(self, data, operation, params, compute):
        # All input fields participate, including time budget, manual availability, draft and quotes.
        # Object key order is irrelevant; array order is retained so validation cannot be bypassed.
        key = json.dumps([operation, data['career_id'], data['id'], params],
                         sort_keys=True, ensure_ascii=False, allow_nan=False, separators=(',', ':'))
        with self._lock:
            if data is not self._scope:
                raise SnapshotChanged('La partida cambió. Actualizá la pantalla.')
            if key in self._entries:
                self._hits += 1
                self._entries.move_to_end(key)
                payload = self._entries[key]
                owner = False
                future = None
            else:
                flight_key = (self._generation, key)
                future = self._flights.get(flight_key)
                owner = future is None
                payload = None
                if owner:
                    if len(self._flights) >= self.max_in_flight:
                        raise SolverFailure('Hay varios cálculos en curso. Esperá a que terminen y volvé a intentar.',
                                            'planning_busy', 429, retryable=False)
                    future = Future()
                    self._flights[flight_key] = future
                    self._computations += 1
                else:
                    self._shared += 1
        if payload is not None:
            return json.loads(payload)
        if not owner:
            return json.loads(future.result())
        try:
            # No application/cache lock is held while building or solving the model.
            payload = json.dumps(compute(), ensure_ascii=False, allow_nan=False, separators=(',', ':')).encode('utf-8')
            size = len(key.encode('utf-8')) + len(payload)
            with self._lock:
                if flight_key[0] == self._generation and data is self._scope and size <= self.max_bytes:
                    self._entries[key] = payload
                    self._bytes += size
                    while len(self._entries) > self.max_entries or self._bytes > self.max_bytes:
                        old_key, old_payload = self._entries.popitem(last=False)
                        self._bytes -= len(old_key.encode('utf-8')) + len(old_payload)
                        self._evictions += 1
                future.set_result(payload)
            # Each caller gets its own mutable result. Cached/shared bytes stay immutable.
            return json.loads(payload)
        except BaseException as error:
            if not future.done():
                future.set_exception(error)
            raise
        finally:
            with self._lock:
                self._flights.pop(flight_key, None)
