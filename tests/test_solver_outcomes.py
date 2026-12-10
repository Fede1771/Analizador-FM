import unittest
from unittest.mock import patch
from ortools.sat.python import cp_model
from football_fixtures import football_dataset
from fm_app.matchday import plan_matches
from fm_app.market import plan_recruitment
from fm_app.solver_support import SolverFailure, SolverTimeout


class SolverOutcomesTest(unittest.TestCase):
    def setUp(self):self.data=football_dataset()

    def test_unknown_is_retryable_without_claiming_infeasibility_for_both_planners(self):
        for function,params,seconds in [(plan_matches,{},6),(plan_recruitment,{'budget':2200,'positions':['MC']},5)]:
            with self.subTest(function=function.__name__),patch.object(cp_model.CpSolver,'solve',return_value=cp_model.UNKNOWN):
                with self.assertRaises(SolverTimeout) as error:function(self.data,params)
                self.assertEqual(error.exception.status,408)
                self.assertTrue(error.exception.payload['retryable'])
                self.assertEqual(error.exception.payload['time_limit_seconds'],seconds)
                self.assertEqual(error.exception.payload['retry_time_limit_seconds'],30)
                self.assertNotIn('No hay un plan compatible',str(error.exception))

    def test_retry_budget_is_used_and_cannot_expand_beyond_30_seconds(self):
        with patch.object(cp_model.CpSolver,'solve',return_value=cp_model.UNKNOWN):
            with self.assertRaises(SolverTimeout) as error:plan_matches(self.data,{'time_limit_seconds':30})
            self.assertFalse(error.exception.payload['retryable'])
        for value in [True,0,31,2.5,'30']:
            for function in [plan_matches,plan_recruitment]:
                with self.subTest(value=value,function=function.__name__),self.assertRaises(ValueError):function(self.data,{'time_limit_seconds':value})

    def test_infeasible_and_invalid_models_have_distinct_nonretryable_errors(self):
        for function,params in [(plan_matches,{}),(plan_recruitment,{'budget':2200,'positions':['MC']})]:
            for status,code,http in [(cp_model.INFEASIBLE,'solver_infeasible',400),(cp_model.MODEL_INVALID,'solver_model_invalid',500)]:
                with self.subTest(function=function.__name__,status=status),patch.object(cp_model.CpSolver,'solve',return_value=status):
                    with self.assertRaises(SolverFailure) as error:function(self.data,params)
                    self.assertEqual(error.exception.payload['code'],code);self.assertEqual(error.exception.status,http)
                    self.assertFalse(error.exception.payload['retryable'])

    def test_feasible_suboptimal_result_is_still_returned(self):
        original=cp_model.CpSolver.solve
        def solve(solver,model):original(solver,model);return cp_model.FEASIBLE
        with patch.object(cp_model.CpSolver,'solve',new=solve):
            result=plan_matches(self.data,{});self.assertFalse(result['optimal']);self.assertEqual(len(result['games'][0]['lineup']),11)
            result=plan_recruitment(self.data,{'budget':2200,'positions':['MC']});self.assertFalse(result['optimal']);self.assertLessEqual(result['spent'],2200)
