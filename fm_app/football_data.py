"""Optional football observations, filtered to the managed club before export."""
from dataclasses import asdict
from collections.abc import Mapping
from datetime import date, datetime, time
from enum import Enum
import hashlib
import heapq
import json
from pathlib import Path
import warnings

from fm_app.storage import atomic_json, read_json


def json_value(value):
    if isinstance(value, (date, datetime, time)):
        return value.isoformat()
    if isinstance(value, Enum):
        return value.value
    if isinstance(value, Mapping):
        return {str(k): json_value(v) for k, v in value.items()}
    if isinstance(value, (list, tuple)):
        return [json_value(v) for v in value]
    return value


def match_key(row):
    return '|'.join(str(row.get(k) if row.get(k) is not None else '?') for k in
                    ('competition_id', 'home_team_id', 'away_team_id', 'date'))


def own_fixture(row, club_uid):
    return ((row.get('home_club_uid') == club_uid and row.get('home_team_slot') == 0) or
            (row.get('away_club_uid') == club_uid and row.get('away_team_slot') == 0))


def extract_football_data(career, club, squad, loans, output, digest):
    """A failed optional reader never discards the readable squad/tactic."""
    import fmsave
    output = Path(output)
    player_ids = {p.uid for p in [*squad, *loans]}
    readers = {}

    def table(name, predicate):
        try:
            with warnings.catch_warnings(record=True) as found:
                warnings.simplefilter('always')
                source = getattr(career, name)()
                rows = [json_value(asdict(r)) for r in source if predicate(r)]
            readers[name] = {'status': 'partial' if found else 'available', 'rows': len(rows),
                             'warnings': [str(w.message)[:250] for w in found]}
            return rows
        except Exception as error:
            readers[name] = {'status': 'unavailable', 'rows': 0, 'reason': str(error)[:300]}
            return []

    fixtures = table('fixtures', lambda r: own_fixture(asdict(r), club.uid))
    keys = {match_key(r) for r in fixtures}
    team_stats = table('team_match_stats', lambda r: match_key(json_value(asdict(r))) in keys)
    injuries = table('injuries', lambda r: r.player_uid in player_ids)
    suspensions = table('suspensions', lambda r: r.player_uid in player_ids)
    player_matches = table('player_match_stats', lambda r: r.player_uid in player_ids)
    payload = {'schema_version': 1, 'reader_version': fmsave.__version__, 'dataset_id': digest[:16],
               'club_uid': club.uid, 'club_nation_id': club.nation_id,
               'game_date': str(career.info.game_date), 'fixtures': fixtures,
               'team_stats': team_stats, 'injuries': injuries, 'suspensions': suspensions,
               'player_matches': player_matches, 'readers': readers}
    atomic_json(output/'football.json', payload)
    return payload


def load_football(folder, report):
    value = read_json(Path(folder)/'football.json')
    if not isinstance(value, dict) or value.get('schema_version') != 1 or value.get('dataset_id') != report['save_sha256'][:16] or value.get('club_uid') != report['club']['uid']:
        return {'available': False, 'club_uid': report['club']['uid'], 'fixtures': [], 'team_stats': [],
                'injuries': [], 'suspensions': [], 'player_matches': [], 'readers': {},
                'reason': 'Esta importación todavía no incluye calendario y rendimiento. Actualizá la lectura de la partida.'}
    for key in ('fixtures', 'team_stats', 'injuries', 'suspensions', 'player_matches'):
        if not isinstance(value.get(key), list) or any(not isinstance(r, dict) for r in value[key]):
            raise ValueError('Datos de calendario o rendimiento inválidos.')
    return {**value, 'available': True}


def extract_market(career, club, output, digest, manager):
    """Bound the exported market using visible attributes, never CA/PA or hidden traits."""
    from fm_app.tactics import ATTRS
    from fm_app.contracts import clean_player
    from fm_app.recommendations import profile, POS_CODES_ES
    players = career.players()
    candidates = [p for p in players if p.club_uid != club.uid and p.age is not None and p.age >= 16]

    def visible_strength(p):
        values = [getattr(p.attributes, k, 0) or 0 for k in ATTRS]
        return sum(sorted(values, reverse=True)[:10])

    chosen = heapq.nlargest(1800, candidates, key=visible_strength)
    chosen += heapq.nlargest(700, (p for p in candidates if p.age <= 21), key=visible_strength)
    rows = []
    seen = set()
    for raw in chosen:
        if raw.uid in seen:
            continue
        seen.add(raw.uid)
        try:
            p = clean_player(json_value(asdict(raw)))
            prof = profile(p, 'possession')
        except (ValueError, KeyError, TypeError):
            continue
        rows.append({'uid': p['uid'], 'name': p['name'], 'age': p['age'], 'club_name': p['club_name'],
                     'positions': p['positions'], 'natural_positions': [POS_CODES_ES.get(x.upper(), x.upper()) for x in p['natural_positions']],
                     'position_primary': POS_CODES_ES.get(prof['position'], prof['position']),
                     'attributes': p['attributes'], 'score': prof['score'], 'best_role': prof['role_name'],
                     'best_role_id': prof['best_role'], 'transfer_value': p['transfer_value'],
                     'wage': p['contract']['wage'], 'contract_end': p['contract']['end'],
                     'eligibility': 'unverified', 'scoring_style': 'possession'})
    career_id = hashlib.sha256(f"{club.uid}:{manager.get('manager_staff_uid', manager.get('manager_name', ''))}".encode()).hexdigest()[:24]
    atomic_json(Path(output)/'scouting.json', rows)
    atomic_json(Path(output)/'scouting_source.json', {'career_id': career_id, 'dataset_id': digest[:16],
                'total_external': len(candidates), 'exported': len(rows),
                'selection': 'Hasta 1800 perfiles por atributos visibles y 700 sub-21, sin duplicados. Elegibilidad de fichaje sin verificar.'})
    return len(rows)
