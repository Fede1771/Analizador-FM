import json
import threading
import time
import unittest
from concurrent.futures import ThreadPoolExecutor
from fm_app.planning_cache import PlanningCache, SnapshotChanged
from fm_app.solver_support import SolverFailure, SolverTimeout


class PlanningCacheTest(unittest.TestCase):
    def setUp(self):
        self.cache=PlanningCache()
        self.data={'id':'save','career_id':'career'}
        self.cache.reset(self.data)

    def test_reordered_object_keys_hit_but_changed_inputs_and_operations_do_not(self):
        calls=[]
        def compute(): calls.append(1);return {'lineup':[1,2]}
        first=self.cache.run(self.data,'match',{'style':'wide','availability':{'2':'auto','1':'available'}},compute)
        first['lineup'].append(9)
        second=self.cache.run(self.data,'match',{'availability':{'1':'available','2':'auto'},'style':'wide'},compute)
        self.assertEqual(second['lineup'],[1,2]);self.assertEqual(len(calls),1)
        for operation,params in [('other',{}),('match',{'style':'press'}),('match',{'time_limit_seconds':30}),('match',{'draft':{'lineup':[2,1]}})]:
            self.cache.run(self.data,operation,params,compute)
        self.assertEqual(len(calls),5)

    def test_simultaneous_readers_share_one_computation_and_independent_results(self):
        started=threading.Event();release=threading.Event()
        def compute(): started.set();self.assertTrue(release.wait(10));return {'rows':[1]}
        with ThreadPoolExecutor(max_workers=8) as pool:
            tasks=[pool.submit(self.cache.run,self.data,'match',{},compute) for _ in range(8)]
            self.assertTrue(started.wait(10))
            deadline=time.monotonic()+10
            while self.cache.snapshot()['shared']<7 and time.monotonic()<deadline: time.sleep(.01)
            release.set()
            results=[f.result(10) for f in tasks]
        self.assertEqual(self.cache.snapshot()['computations'],1)
        self.assertEqual(self.cache.snapshot()['shared'],7)
        results[0]['rows'].append(2);self.assertEqual(results[1]['rows'],[1])

    def test_failed_calculation_is_shared_but_never_cached(self):
        started=threading.Event();release=threading.Event()
        def fail(): started.set();release.wait(10);raise SolverTimeout(6)
        with ThreadPoolExecutor(max_workers=2) as pool:
            a=pool.submit(self.cache.run,self.data,'match',{},fail);self.assertTrue(started.wait(10))
            b=pool.submit(self.cache.run,self.data,'match',{},fail)
            deadline=time.monotonic()+10
            while self.cache.snapshot()['shared']<1 and time.monotonic()<deadline: time.sleep(.01)
            release.set()
            for task in [a,b]:
                with self.assertRaises(SolverTimeout):task.result(10)
        self.assertEqual(self.cache.snapshot()['entries'],0)
        self.assertEqual(self.cache.run(self.data,'match',{},lambda:{'ok':True}),{'ok':True})

    def test_replaced_snapshot_even_with_same_ids_invalidates_and_old_work_cannot_repopulate(self):
        old=self.data;started=threading.Event();release=threading.Event()
        def compute():started.set();release.wait(10);return {'old':True}
        with ThreadPoolExecutor(max_workers=1) as pool:
            pending=pool.submit(self.cache.run,old,'match',{},compute);self.assertTrue(started.wait(10))
            self.data=dict(old);self.cache.reset(self.data)
            self.assertEqual(self.cache.run(self.data,'match',{},lambda:{'new':True}),{'new':True})
            release.set();self.assertEqual(pending.result(10),{'old':True})
        self.assertEqual(self.cache.run(self.data,'match',{},lambda:self.fail('Cache overwritten')),{'new':True})
        with self.assertRaises(SnapshotChanged):self.cache.run(old,'match',{},lambda:None)

    def test_lru_entry_and_byte_budgets_and_oversized_results(self):
        cache=PlanningCache(max_entries=2,max_bytes=180);cache.reset(self.data)
        for n in range(3):cache.run(self.data,'m',{'n':n},lambda:{'text':'x'*30})
        self.assertLessEqual(cache.snapshot()['entries'],2);self.assertLessEqual(cache.snapshot()['bytes'],180)
        self.assertGreater(cache.snapshot()['evictions'],0)
        recent=PlanningCache(max_entries=2);recent.reset(self.data)
        calls=[]
        def value(n):calls.append(n);return {'value':n}
        for n in [0,1,0,2,0,1]:recent.run(self.data,'m',{'n':n},lambda n=n:value(n))
        self.assertEqual(calls,[0,1,2,1])
        calls=[]
        for _ in range(2):cache.run(self.data,'huge',{},lambda:(calls.append(1) or {'text':'x'*500}))
        self.assertEqual(len(calls),2);self.assertLessEqual(cache.snapshot()['bytes'],180)

    def test_distinct_active_calculations_are_bounded_and_same_request_can_join(self):
        cache=PlanningCache(max_in_flight=1);cache.reset(self.data)
        started=threading.Event();release=threading.Event()
        def compute():started.set();release.wait(10);return {'ok':True}
        with ThreadPoolExecutor(max_workers=1) as pool:
            pending=pool.submit(cache.run,self.data,'m',{},compute);self.assertTrue(started.wait(10))
            try:
                with self.assertRaises(SolverFailure) as error:cache.run(self.data,'different',{},compute)
                self.assertEqual(error.exception.status,429)
            finally:release.set()
            pending.result(10)

    def test_nonfinite_input_is_rejected_before_computation(self):
        with self.assertRaises(ValueError):self.cache.run(self.data,'m',{'budget':float('nan')},lambda:self.fail('ran'))
