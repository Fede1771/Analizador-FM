"""Check the packaged app and planning services with an isolated synthetic career."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import socket
import subprocess
import sys
from tempfile import TemporaryDirectory
import time
import urllib.request
import urllib.error

ROOT=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(ROOT),str(ROOT/'tests')]
from fixtures import write_snapshot
from football_fixtures import football_dataset
from fm_app.storage import atomic_json


def main():
    parser=argparse.ArgumentParser();parser.add_argument('executable',type=Path);args=parser.parse_args()
    executable=args.executable.resolve()
    if not executable.is_file():raise SystemExit('No existe el ejecutable.')
    temp_root=ROOT/'.tmp';temp_root.mkdir(exist_ok=True)
    with TemporaryDirectory(prefix='packaged-smoke-',dir=temp_root) as temp:
        folder=Path(temp).resolve()
        if not folder.is_relative_to(temp_root.resolve()):raise SystemExit('Temporal fuera del proyecto.')
        imports=folder/'imports';import_id='a'*32
        data=write_snapshot(imports/import_id/'output')
        football=football_dataset()
        atomic_json(imports/import_id/'output/football.json',{**football['football'],'schema_version':1,'dataset_id':data['id']})
        atomic_json(imports/import_id/'output/scouting.json',football['scouting'])
        atomic_json(imports/'current.json',{'folder':import_id})
        with socket.socket() as probe:
            probe.bind(('127.0.0.1',0));port=probe.getsockname()[1]
        process=subprocess.Popen([str(executable),'--headless','--no-sync','--port',str(port)],cwd=ROOT,
            env={**os.environ,'TOUCHLINE_DATA_DIR':str(folder)},
            creationflags=subprocess.CREATE_NO_WINDOW if sys.platform=='win32' else 0)
        base=f'http://127.0.0.1:{port}'
        def request(path,body=None,raw=False):
            req=urllib.request.Request(base+path,data=json.dumps(body).encode() if body is not None else None,
                headers={'Content-Type':'application/json','X-FM-App':'1'})
            with urllib.request.urlopen(req,timeout=30) as response:return response.read() if raw else json.load(response)
        try:
            deadline=time.monotonic()+60
            while True:
                try:status=request('/api/status');break
                except OSError:
                    if process.poll() is not None or time.monotonic()>deadline:raise
                    time.sleep(.2)
            assert status['dataset_id']==data['id']
            assert b'FM Hub \xc2\xb7 Analizador FM27' in request('/',raw=True)
            body={'dataset_id':data['id'],'style':'possession','primary_slot':0}
            assert len(request('/api/analyze',body)['tactics'])==3
            assert len(request('/api/simulate',{**body,'formation':'433'})['lineup'])==11
            assert len(request('/api/planning')['history'])==1
            planning_body={**body,'career_id':data['career_id']}
            match_body={**planning_body,'formation':'433'}
            match=request('/api/matchday',match_body)
            assert len(match['games'][0]['lineup'])==11
            assert request('/api/matchday',match_body)==match
            for endpoint,values in [('/api/matchday',match_body),('/api/market/plan',{**planning_body,'budget':2200,'positions':['MC']})]:
                try:
                    request(endpoint,{**values,'time_limit_seconds':0})
                    raise AssertionError('Invalid solver budget accepted by packaged app')
                except urllib.error.HTTPError as error:
                    try:
                        assert error.code==400
                        assert 'tiempo de cálculo' in json.load(error)['error']
                    finally:error.close()
            assert request('/api/performance',planning_body)['summary']['matches']==3
            assert request('/api/market/search',planning_body)['count']==6
            similar=request('/api/market/search',{**planning_body,'similar_uid':3,'similar_mode':'style'})
            assert similar['similarity']['uid']==3 and similar['rows']
            staff=request('/api/staff',{'career_id':data['career_id'],'source':'csv','role':'scout','csv':'uid;name;wage;judging_ability;judging_potential;tactical_knowledge;determination\n1;Synthetic staff;100;20;10;10;10'})
            assert len(staff['roles'])==17 and staff['rows'][0]['score']==66.67
            team=request('/api/staff',{'career_id':data['career_id'],'source':'csv','team_roles':['scout'],'team_budget':100})
            assert len(team['team']['selected'])==1 and team['team']['wage']==100
            assert request('/api/live/view',{})['state']=='idle'
            assert request('/api/market/plan',{**planning_body,'formation':'433','positions':['MC','DC'],'budget':2200})['spent']<=2200
            strategy=request('/api/strategy',{**planning_body,'action':'record_change','name':'Smoke aplicado','date':'2026-10-08'})
            assert len(strategy['interventions'])==1
            assert request('/api/compare',{**planning_body,'left':1,'right':2})['delta']['overall']==5
            saved=request('/api/planning',{**planning_body,'action':'save_scenario','name':'Smoke','preferences':{'formation':'433'}})
            assert saved['scenarios'][0]['name']=='Smoke'
            assert request('/api/data')['contract_coverage']['unknown']==26
            for name in (p.relative_to(ROOT/'web').as_posix() for p in (ROOT/'web').rglob('*') if p.suffix in ('.html','.css','.js','.svg','.ico','.png','.txt','.json')):
                raw=request('/'+name,raw=True)
                # The legacy public icon URL intentionally serves the current FM Hub brand.
                expected = 'fmhub.ico' if name in ('app_icon.ico','favicon.ico') else name
                assert hashlib.sha256(raw).digest()==hashlib.sha256((ROOT/'web'/expected).read_bytes()).digest(),name
            packaged_web=executable.parent/'_internal/web'
            for source in (ROOT/'web/vendor').iterdir():
                assert hashlib.sha256(source.read_bytes()).digest()==hashlib.sha256((packaged_web/'vendor'/source.name).read_bytes()).digest(),source.name
            assert request('/api/data')['id']==data['id']
            request('/api/shutdown',{})
            process.wait(timeout=20)
            assert process.returncode==0
            print('PACKAGED SMOKE OK: restore, analysis, comparison, scenarios, matchday CP-SAT, performance, joint recruitment, strategy, all local web/vendor resources, clean shutdown. Synthetic data only.')
        finally:
            if process.poll() is None:process.terminate();process.wait(timeout=10)


if __name__=='__main__':main()
