from copy import deepcopy
from pathlib import Path
from tempfile import TemporaryDirectory
import json
import unittest

from fixtures import dataset, write_snapshot, player
from fm_app.data_quality import contract_report, scouting_report, link_legacy_scouting
from fm_app.planning import PlanningStore, compare_players, MAX_OBSERVATIONS
from fm_app.recommendations import evaluate_squad_overcrowding


class DataQualityTests(unittest.TestCase):
    def test_one_invalid_contract_does_not_erase_other_contracts(self):
        people = [dict(player(1, 'mc'), contract={'end': '2027-06-30'}),
                  dict(player(2, 'mc'), contract={'end': 'invalid'}), player(3, 'mc')]
        alerts, coverage = contract_report(people, '2026-12-06')
        self.assertEqual([a['player_uid'] for a in alerts], [1])
        self.assertEqual((coverage['evaluated'], coverage['unknown']), (1, 2))
        self.assertEqual(len(coverage['unknown_players']), 2)
        self.assertNotIn('1 de enero', alerts[0]['action'])

    def test_unknown_date_and_expired_contract_are_explicit(self):
        people = [dict(player(1, 'mc'), contract={'end': '2026-01-01'})]
        alerts, coverage = contract_report(people, None)
        self.assertFalse(alerts)
        self.assertEqual(coverage['unknown'], 1)
        alerts, _ = contract_report(people, '2026-12-06')
        self.assertEqual(alerts[0]['badge'], 'Vencido')

    def test_scouting_cache_never_crosses_careers_and_preserves_date(self):
        with TemporaryDirectory() as tmp:
            root = Path(tmp)/'imports'
            first = root/'first'/'output'
            data = write_snapshot(first)
            report = json.loads((first/'validation.json').read_text())
            second = root/'second'/'output'; second.mkdir(parents=True)
            rows, source = scouting_report(second, data['career_id'], {**report, 'save_sha256': 'b'*64})
            self.assertEqual(len(rows), 6)
            self.assertEqual(source['origin'], 'career_cache')
            self.assertEqual(source['date'], data['date'])
            self.assertEqual(source['dataset_id'], data['id'])
            self.assertFalse(scouting_report(second, 'another-career', report)[0])

    def test_unstamped_legacy_is_hidden_until_manually_linked(self):
        with TemporaryDirectory() as tmp:
            root = Path(tmp)/'imports'; folder=root/'one'/'output'; folder.mkdir(parents=True)
            rows=[{'uid': 42, 'name': 'Legacy', 'score': 70}]
            (folder/'scouting.json').write_text(json.dumps(rows))
            data={'id':'save','career_id':'career'}
            result, source=scouting_report(folder,'career',{'save_sha256':'a'*64})
            self.assertEqual(result,[])
            self.assertEqual(source['origin'],'unverified_legacy')
            link_legacy_scouting(root,data,{'players':rows})
            result,source=scouting_report(folder,'career',{})
            self.assertEqual(result[0]['uid'],rows[0]['uid'])
            self.assertEqual(source['origin'],'manual_link')
            self.assertIsNone(source['date'])

    def test_overcrowding_never_invents_age_or_score_and_preserves_zero(self):
        people=[player(i,'mc') for i in range(1,5)]
        people[-1]['age']=None
        profiles={1:{'score':90},2:{'score':80},3:{'score':0},4:{'score':None}}
        # Unknown scores sort behind measured zero without comparing None to numbers.
        result=evaluate_squad_overcrowding([],people,profiles)
        unknown=result['by_uid'][4]
        self.assertIsNone(unknown['age']);self.assertIsNone(unknown['score'])
        self.assertEqual(unknown['action'],'review')
        self.assertEqual(result['by_uid'][3]['score'],0)


class PlanningTests(unittest.TestCase):
    def setUp(self):
        self.temp=TemporaryDirectory();self.addCleanup(self.temp.cleanup)
        self.store=PlanningStore(Path(self.temp.name))
        self.data=dataset()

    def test_history_deduplicates_rebuilds_and_isolates_careers(self):
        self.store.record(self.data);self.store.record(self.data)
        second=deepcopy(self.data);second['id']='second';second['date']='2026-11-24'
        second['players'][0]['attributes']['passing']+=1
        self.store.record(second)
        history=self.store.read(second)['history']
        self.assertEqual(len(history),2)
        self.assertEqual(history[1]['players'][0]['attributes']['passing']-history[0]['players'][0]['attributes']['passing'],1)
        self.assertIn('formula_version',history[0])
        self.assertEqual(self.store.read({**second,'career_id':'other'})['history'],[])

    def test_history_retention_is_bounded(self):
        for i in range(MAX_OBSERVATIONS+1):
            self.store.record({**self.data,'id':str(i),'players':self.data['players'][:1],'loans':[]})
        history=self.store.read(self.data)['history']
        self.assertEqual(len(history),MAX_OBSERVATIONS)
        self.assertEqual(history[0]['dataset_id'],'1')

    def test_corrupt_planning_is_preserved_for_recovery(self):
        path=self.store.path(self.data['career_id']);path.parent.mkdir(parents=True)
        path.write_text('{broken',encoding='utf-8')
        with self.assertRaises(ValueError):self.store.record(self.data)
        self.assertEqual(path.read_text(encoding='utf-8'),'{broken')

    def test_draft_rejects_foreign_players_and_unknown_instructions(self):
        from fm_app.tactics import FORMATION_CATALOG
        slots=FORMATION_CATALOG[0]['slots']
        draft={'career_id':self.data['career_id'],'name':'Mi once','style':'possession','team':{},
               'lineup':[{'uid':'','ip_position':s['ip_position'],'oop_position':s['oop_position'],'ip_role':'','oop_role':'','instructions':{}} for s in slots]}
        params={'name':'Once','preferences':{},'draft':draft}
        self.assertEqual(len(self.store.save_scenario(self.data,params)['scenarios']),1)
        draft['lineup'][0]['uid']=9999
        with self.assertRaises(ValueError):self.store.save_scenario(self.data,params)
        draft['lineup'][0]['uid']=''
        draft['lineup'][0]['instructions']={'unknown':'Yes'}
        with self.assertRaises(ValueError):self.store.save_scenario(self.data,params)

    def test_scenarios_survive_restart_and_support_rename_and_remove(self):
        params={'name':'Rotación','preferences':{'formation':'433','style':'wide','primary_slot':0,'excluded':[1]},'draft':None}
        value=self.store.save_scenario(self.data,params)
        scenario=value['scenarios'][0]
        self.assertEqual(PlanningStore(Path(self.temp.name)).read(self.data)['scenarios'][0],scenario)
        value=self.store.save_scenario(self.data,{**params,'scenario_id':scenario['id'],'name':'Alternativa'})
        self.assertEqual(len(value['scenarios']),1)
        self.assertEqual(value['scenarios'][0]['name'],'Alternativa')
        self.assertEqual(self.store.delete_scenario(self.data,scenario['id'])['scenarios'],[])
        with self.assertRaises(ValueError):self.store.save_scenario(self.data,{**params,'name':' '})

    def test_compare_uses_same_role_and_reports_both_phase_changes(self):
        result=compare_players(self.data,{'left':1,'right':2})
        self.assertEqual(result['delta'],{'ip':5.0,'oop':5.0,'overall':5.0})
        identical=compare_players(self.data,{'left':1,'right':1})
        self.assertEqual(identical['delta']['overall'],0)
        for params in ({'left':True,'right':2},{'left':1,'right':999},{'left':1,'right':2,'ip_role':'invalid'}):
            with self.assertRaises(ValueError):compare_players(self.data,params)
