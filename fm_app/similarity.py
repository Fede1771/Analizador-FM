"""Visible-attribute neighbours; no hidden ability or personality enters the score."""
import math
from fm_app.tactics import ATTRS
from fm_app.matchday import integer

GK = {'aerial_reach','command_of_area','communication','handling','kicking','one_on_ones','reflexes','rushing_out','throwing','eccentricity','punching'}

def rank_similar(data, rows, uid, mode='level'):
    reference=next((p for p in [*data['players'],*data.get('loans',[]),*data.get('scouting',[])] if p['uid']==uid),None)
    if reference is None: raise ValueError('El jugador de referencia ya no pertenece a esta lectura.')
    if mode not in ('level','style'): raise ValueError('Modo de similitud desconocido.')
    def keeper(p):
        return any(str(k).lower() in ('gk','por') for k in p.get('natural_positions',[]))
    keys=[k for k in ATTRS if keeper(reference) or k not in GK]
    result=[]
    for row in rows:
        if row['uid']==uid or keeper(row)!=keeper(reference): continue
        common=[k for k in keys if type(reference.get('attributes',{}).get(k)) in (int,float) and 1<=reference['attributes'][k]<=20 and type(row.get('attributes',{}).get(k)) in (int,float) and 1<=row['attributes'][k]<=20]
        if len(common)<max(8,math.ceil(len(keys)*.8)): continue
        a=[reference['attributes'][k] for k in common];b=[row['attributes'][k] for k in common]
        if mode=='style':
            ma=sum(a)/len(a);mb=sum(b)/len(b);a=[v-ma for v in a];b=[v-mb for v in b]
        distance=math.sqrt(sum((x-y)**2 for x,y in zip(a,b))/len(a))
        similarity=round(max(0,100*(1-distance/19)),2)
        differences=sorted(common,key=lambda k:abs(row['attributes'][k]-reference['attributes'][k]),reverse=True)[:3]
        result.append({**row,'similarity':similarity,'attribute_distance':round(distance,3),'similarity_coverage':len(common),
            'similarity_differences':[{'attribute':k,'reference':reference['attributes'][k],'candidate':row['attributes'][k]} for k in differences]})
    result.sort(key=lambda r:(-r['similarity'],-(r.get('score') or 0),r['uid']))
    return result, {'uid':uid,'name':reference['name'],'mode':mode,'attributes':len(keys),
        'method':'100 × (1 − RMSE/19). Estilo resta la media de atributos de cada jugador; nivel conserva la magnitud. Se exige 80 % de atributos comparables. No es una predicción de rendimiento.'}
