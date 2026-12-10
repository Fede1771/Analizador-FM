import unittest,math,json
from copy import deepcopy
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest.mock import patch
from football_fixtures import football_dataset
from fm_app.market import search_market
from fm_app.similarity import rank_similar
from fm_app.staff import parse_staff_csv,staff_view,LABELS,DUTCH,ROLES
from fm_app.scout_tools import ScoutTools,sanitize_dump

class ScoutToolsTests(unittest.TestCase):
 def test_neighbours_keep_level_and_relative_style_distinct(self):
  data=football_dataset();ref=data['players'][2];candidate=deepcopy(ref);candidate.update(uid=9999,name='Sustituto');candidate['attributes']={k:v-2 if v is not None else None for k,v in ref['attributes'].items()}
  level,_=rank_similar(data,[candidate],ref['uid'],'level');style,_=rank_similar(data,[candidate],ref['uid'],'style')
  self.assertGreater(style[0]['similarity'],level[0]['similarity']);self.assertEqual(style[0]['similarity'],100)
 def test_neighbours_reject_missing_reference_and_bad_mode(self):
  data=football_dataset()
  for uid,mode in [(999999,'level'),(data['players'][2]['uid'],'nonsense')]:
   with self.assertRaises(ValueError):rank_similar(data,[],uid,mode)
 def test_missing_values_do_not_look_identical(self):
  data=football_dataset();ref=data['players'][2];candidate={**ref,'uid':999,'attributes':{'passing':15}}
  rows,_=rank_similar(data,[candidate,ref],ref['uid']);self.assertEqual(rows,[])
 def test_market_similarity_remains_filterable_and_excludes_self(self):
  data=football_dataset();result=search_market(data,{'similar_uid':data['players'][2]['uid'],'age_max':25,'max_wage':100,'similar_mode':'style'})
  self.assertIsNotNone(result['similarity']);self.assertTrue(all(r['age']<=25 and r['wage']<=100 for r in result['rows']))
  capped=search_market(data,{'similar_uid':data['players'][2]['uid'],'max_value':1100,'similar_mode':'level'})
  self.assertTrue(capped['rows'] and all(r['transfer_value']<=1100 for r in capped['rows']))
  self.assertEqual(len(search_market(data,{'max_value':1000})['rows']),1)
 def test_csv_unknowns_and_coverage_are_explicit(self):
  rows=parse_staff_csv('uid;name;judging_ability;judging_potential;tactical_knowledge;determination\n1;Empleado;20;10;10;10\n2;Desconocido;20;;;')
  result=staff_view(rows,{'role':'scout'},{'origin':'test'})
  self.assertAlmostEqual(result['rows'][0]['score'],66.67,places=2);self.assertIsNone(result['rows'][1]['score']);self.assertEqual(result['rows'][1]['coverage'],33.3)
 def test_spanish_headers_quotes_and_zero_salary(self):
  rows=parse_staff_csv('uid;Nombre;Club;Salario;Juzgar habilidad\n1;"Nombre; compuesto";Club;0;15')
  self.assertEqual(rows[0]['wage'],0);self.assertEqual(rows[0]['attributes']['judging_ability'],15)
 def test_short_csv_rows_report_validation_instead_of_crashing(self):
  with self.assertRaises(ValueError):parse_staff_csv('uid;name;club\n1')
  rows=parse_staff_csv('uid;name;club\n1;Empleado')
  self.assertEqual(rows[0]['club_name'],'')
  with self.assertRaises(ValueError):parse_staff_csv('uid;name\n01;A\n1;B')
 def test_csv_invalid_and_duplicate_ids_and_attributes(self):
  for text in ['uid;name\n1;A\n1;B','uid;name;judging_ability\n1;A;0','uid;name;judging_ability\n1;A;NaN','name\n','uid;name\n-1;A']:
   with self.subTest(text=text),self.assertRaises(ValueError):parse_staff_csv(text)
 def test_staff_weights_and_complete_role_catalog(self):
  self.assertEqual(len(ROLES),17);self.assertEqual(set(DUTCH.values()),set(LABELS))
  for weights in [{'unknown':1},{'judging_ability':float('nan')},{'judging_ability':0},{'judging_ability':11}]:
   with self.assertRaises(ValueError):staff_view([],{'weights':weights},{})
  rows=parse_staff_csv('name;judging_ability\nA;16')
  self.assertEqual(staff_view(rows,{'weights':{'judging_ability':2}},{})['rows'][0]['score'],80)
 def test_csv_is_scoped_to_career_and_survives_bad_import(self):
  with TemporaryDirectory() as tmp:
   s=ScoutTools(tmp);a={'career_id':'a'};b={'career_id':'b'}
   s.staff(a,{'csv':'name;judging_ability\nA;16'})
   self.assertEqual(s.staff(b,{})['count'],0)
   with self.assertRaises(ValueError):s.staff(a,{'csv':'name;judging_ability\nA;99'})
   self.assertEqual(s.staff(a,{})['count'],1);s.close()
 def test_live_capture_discards_hidden_values_and_rejects_unverified_builds(self):
  raw={'meta':{'versionOk':True,'game':'FM27','gameVersion':'test'},'players':[{'id':1,'name':'A','age':20,'attrs':{'Pace':15,'Handling':0,'Consistency':20},'ca':180,'pa':200}],'staff':[{'id':2,'staffAttrs':{'Jeugd':15,'KV_vangen':10},'ca':180}]}
  clean=sanitize_dump(raw);self.assertNotIn('ca',clean['players'][0]);self.assertNotIn('consistency',clean['players'][0]['attributes']);self.assertIsNone(clean['players'][0]['attributes']['handling']);self.assertEqual(clean['staff'][0]['attributes'],{'youngsters':15})
  with self.assertRaises(ValueError):sanitize_dump({**raw,'meta':{'versionOk':False}})
 def test_live_filters_do_not_mix_imported_data(self):
  with TemporaryDirectory() as tmp:
   s=ScoutTools(tmp);s.snapshot={'meta':{'currency':'GBP'},'total_players':2,'staff':[],'players':[{'uid':1,'name':'Jugador','club_name':'Club','age':20,'wage':0,'transfer_value':5000,'positions':['MC']},{'uid':2,'name':'Otro','club_name':'Club','age':30,'wage':None,'transfer_value':20000,'positions':['DC']}]}
   r=s.view({'age_max':25,'max_wage':0,'max_value':6000,'position':'MC'});self.assertEqual([p['uid'] for p in r['rows']],[1])
   self.assertEqual(s.view({'age_max':25,'max_value':4000})['rows'],[]);s.close()
 def test_live_presets_persist_validate_and_cap_at_fifteen(self):
  with TemporaryDirectory() as tmp:
   s=ScoutTools(tmp)
   saved=s.save_live_preset({'name':'Sub-21 baratos','filters':{'query':'Club','position':'MC','age_max':21,'max_wage':500,'max_value':10000}})
   self.assertEqual(len(saved),1);self.assertEqual(saved[0]['filters']['max_value'],10000)
   reopened=ScoutTools(tmp);self.assertEqual(reopened.live_presets()[0]['name'],'Sub-21 baratos')
   with self.assertRaises(ValueError):reopened.save_live_preset({'name':' ','filters':{}})
   for i in range(14):reopened.save_live_preset({'name':f'Filtro {i}','filters':{}})
   with self.assertRaises(ValueError):reopened.save_live_preset({'name':'Exceso','filters':{}})
   remaining=reopened.delete_live_preset(saved[0]['id']);self.assertEqual(len(remaining),14);s.close();reopened.close()
 def test_failed_scanner_spawn_can_be_retried(self):
  with TemporaryDirectory() as tmp:
   s=ScoutTools(tmp)
   with patch.object(s,'scanner',return_value=Path(__file__)),patch('fm_app.scout_tools.subprocess.Popen',side_effect=OSError('test')):
    for _ in range(2):
     with self.assertRaises(ValueError):s.start('both')
     self.assertEqual(s.status['state'],'error')
   s.close()
 def test_joint_staff_assignment_is_unique_and_budgeted(self):
  from fm_app.staff import staff_team
  a={'uid':1,'name':'Polivalente','club_name':'Club','wage':100,'attributes':{k:20 for k in LABELS}}
  b={'uid':2,'name':'Alternativa','club_name':'Club','wage':50,'attributes':{k:15 for k in LABELS}}
  result=staff_team([a,b],{'team_roles':['scout','physio'],'team_budget':150})
  self.assertEqual(len(result['selected']),2);self.assertEqual(len({p['uid'] for p in result['selected']}),2);self.assertEqual(result['wage'],150)
  limited=staff_team([a,b],{'team_roles':['scout','physio'],'team_budget':50})
  self.assertEqual(len(limited['selected']),1);self.assertEqual(len(limited['unfilled']),1)
if __name__=='__main__':unittest.main()
