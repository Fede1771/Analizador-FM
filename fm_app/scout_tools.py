"""Isolated on-demand read-only capture, never substitutes an imported save."""
import hashlib,json,os,re,subprocess,sys,threading,uuid
from pathlib import Path
from fm_app.storage import ROOT,atomic_json,read_json
from fm_app.staff import DUTCH,valid_attribute,parse_staff_csv,staff_view
from fm_app.market import normalized,amount

def snake(key):return re.sub(r'(?<!^)(?=[A-Z])','_',key).lower()

def sanitize_dump(raw):
    meta=raw.get('meta',{})
    if not isinstance(meta,dict) or meta.get('versionOk') is not True:raise ValueError('La versión del juego no está verificada por este lector. Se conserva la captura anterior.')
    players=[];staff=[]
    for p in raw.get('players',[]):
        attrs={snake(k):(valid_attribute(v) if v else None) for k,v in p.get('attrs',{}).items() if k not in ('Dirtiness','Consistency','ImportantMatches','InjuryProneness','Versatility')}
        # Irregular legacy names are mapped explicitly; hidden ability is discarded.
        for old,new in {'free_kicks':'free_kick_taking'}.items():
            if old in attrs:attrs[new]=attrs.pop(old)
        players.append({'uid':int(p['id']),'name':str(p.get('name',''))[:160],'age':p.get('age'),'club_name':str(p.get('club',''))[:160],
          'wage':p.get('wage'),'transfer_value':p.get('value'),'positions':p.get('posArr',[]),'attributes':attrs})
    for p in raw.get('staff',[]):
        staff.append({'uid':int(p['id']),'name':str(p.get('name',''))[:160],'club_name':str(p.get('club',''))[:160],
          'wage':p.get('wage'),'attributes':{DUTCH[k]:valid_attribute(v) for k,v in p.get('staffAttrs',{}).items() if k in DUTCH and v}})
    # Retain bounded useful profiles, without hidden stats, staff personality or CA/PA.
    total=len(players);players.sort(key=lambda p:-sum(v or 0 for v in p['attributes'].values()))
    return {'meta':{k:meta.get(k) for k in ('game','gameVersion','gameDate','gameDateSource','generated','currency','myClub','manager')},
      'players':players[:50000],'staff':staff[:50000],'total_players':total}

class ScoutTools:
    def __init__(self,storage):
        self.root=Path(storage)/'scout-tools';self.lock=threading.RLock();self.snapshot=None;self.status={'state':'idle'};self.process=None;self.closed=False
    def scanner(self):
        candidates=[Path(sys.executable).parent.parent/'scanner/FMHub.Scanner.exe',ROOT/'build/scanner/FMHub.Scanner.exe']
        return next((p for p in candidates if p.is_file()),candidates[0])
    def start(self,db):
        if db not in ('men','women','both'):raise ValueError('Elegí la base de jugadores a leer.')
        with self.lock:
            if self.closed:raise ValueError('La aplicación se está cerrando.')
            if self.status['state']=='scanning':raise ValueError('Ya hay una captura en curso.')
            if not self.scanner().is_file():raise ValueError('El lector en vivo no está incluido en esta compilación.')
            folder=self.root/'captures'/uuid.uuid4().hex;folder.mkdir(parents=True)
            atomic_json(folder/'scan-config.json',{'db':db})
            # Upstream scanner expects compact config for db selection.
            (folder/'scan-config.json').write_text(json.dumps({'db':db},separators=(',',':')),encoding='utf-8')
            self.status={'state':'scanning','message':'Leyendo Football Manager. Podés seguir usando la app.'}
            try:
                self.process=subprocess.Popen([str(self.scanner()),'scan'],env={**os.environ,'FMHUB_SCAN_DIR':str(folder)},stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0))
            except OSError:
                self.status={'state':'error','message':'No se pudo iniciar el lector en vivo.'}
                raise ValueError(self.status['message']) from None
            threading.Thread(target=self._finish,args=(self.process,folder),daemon=True).start()
            return dict(self.status)
    def _finish(self,process,folder):
        try:
            try:code=process.wait(timeout=180)
            except subprocess.TimeoutExpired:
                process.kill();process.wait();raise ValueError('La captura superó tres minutos. La lectura anterior se conserva.')
            status=read_json(folder/'status.json',{})
            if code or status.get('state')!='done':raise ValueError(status.get('error') or 'El lector no pudo completar la captura. Probá con la partida cargada y FM abierto normalmente.')
            path=folder/'dump.json'
            if path.stat().st_size>300*1024*1024:raise ValueError('La captura supera el límite de 300 MiB.')
            snapshot=sanitize_dump(read_json(path))
            with self.lock:
                if not self.closed and self.process is process:self.snapshot=snapshot;self.status={'state':'done','message':'Captura disponible. No reemplaza la partida importada.'}
        except Exception as e:
            with self.lock:
                if self.process is process and not self.closed and self.status['state']!='cancelled':self.status={'state':'error','message':str(e)[:600]}
        finally:
            # This UUID directory is created by us; discard the raw hidden data immediately.
            (folder/'dump.json').unlink(missing_ok=True)
            (folder/'dump.json.tmp').unlink(missing_ok=True)
            (folder/'diagnostics.txt').unlink(missing_ok=True)
    def view(self,params):
        with self.lock:snap=self.snapshot;status=dict(self.status)
        if not snap:return {**status,'rows':[],'count':0}
        query=normalized(str(params.get('query',''))[:120]);position=params.get('position','all')
        age=params.get('age_max',65)
        if type(age) is not int or not 12<=age<=65:raise ValueError('Edad máxima inválida.')
        wage=amount(params.get('max_wage'),'Salario máximo',True)
        rows=[p for p in snap['players'] if (not query or query in normalized(p['name']+' '+p['club_name'])) and (p['age'] is not None and p['age']<=age) and (position=='all' or position in p['positions']) and (wage is None or p['wage'] is not None and p['wage']<=wage)]
        return {**status,'meta':snap['meta'],'rows':rows[:100],'count':len(rows),'retained':len(snap['players']),'total':snap['total_players']}
    def staff(self,data,params):
        source=params.get('source','csv')
        if source=='live':
            with self.lock:snapshot=self.snapshot
            rows=snapshot['staff'] if snapshot else []
            provenance={'origin':'Captura del juego abierto','meta':snapshot['meta'] if snapshot else None}
        elif source=='csv':
            key=hashlib.sha256((data['career_id'] if data else 'local').encode()).hexdigest()
            path=self.root/'staff'/(key+'.json')
            if 'csv' in params:
                rows=parse_staff_csv(params['csv']);atomic_json(path,{'rows':rows})
            else:rows=read_json(path,{'rows':[]})['rows']
            provenance={'origin':'CSV importado para esta carrera' if data else 'CSV local (sin carrera cargada)'}
        else:raise ValueError('Origen de empleados desconocido.')
        return staff_view(rows,params,provenance)
    def cancel(self):
        with self.lock:
            p=self.process
            if p is not None and p.poll() is None:p.terminate()
            self.status={'state':'cancelled','message':'Captura cancelada. La captura anterior se conserva.'}
            return dict(self.status)
    def close(self):
        with self.lock:
            self.closed=True;p=self.process
        if p is not None and p.poll() is None:
            p.terminate()
            try:p.wait(timeout=3)
            except subprocess.TimeoutExpired:p.kill();p.wait()
