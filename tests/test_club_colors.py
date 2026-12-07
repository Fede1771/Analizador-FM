from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from tempfile import TemporaryDirectory
import threading
import time
import unittest
from unittest.mock import patch

from fm_app.club_colors import ClubColors, choose_team, color, espn, palette, public_json


class ClubColorsTests(unittest.TestCase):
    def setUp(self):
        self.temp=TemporaryDirectory();self.root=Path(self.temp.name)
        self.data={'club':'Bradford City','club_uid':123,'club_gender':'men','id':'private-save','career_id':'private-career'}
        self.result=palette('8a2035','ffcc00','ESPN','https://www.espn.com/soccer/team/_/id/38','Bradford City')
        no_network=patch('fm_app.club_colors.sportsdb',return_value=None)
        no_network.start();self.addCleanup(no_network.stop)

    def tearDown(self):self.temp.cleanup()

    def test_complete_identity_and_ambiguity(self):
        names=lambda r:[r['name']]
        self.assertIsNone(choose_team('Racing Club de Avellaneda',[{'name':'Racing de Ferrol'}],names))
        self.assertIsNone(choose_team('FC Central',[{'name':'Central'},{'name':'Club Central'}],names))
        self.assertEqual(choose_team('Club Atlético Vélez Sarsfield',[{'name':'Vélez Sarsfield'}],names)['name'],'Vélez Sarsfield')
        self.assertEqual(choose_team('Racing Club de Avellaneda',[{'name':'Racing Club'}],names,['Racing Club'])['name'],'Racing Club')

    def test_hex_validation_and_missing_secondary_are_explicit(self):
        self.assertIsNone(color('#fff; background:red'))
        self.assertIsNone(color('javascript:alert(1)'))
        self.assertEqual(color('FFFFFF'),'#ffffff')
        self.assertTrue(palette('000000',None,'ESPN','https://www.espn.com','Club')['secondary_adapted'])

    def test_espn_validates_sport_identity_and_destination(self):
        row={'sport':'soccer','displayName':'Bradford City','uid':'s:600~t:38','defaultLeagueSlug':'eng.3'}
        search={'results':[{'type':'team','contents':[row,dict(row,sport='basketball')]}]}
        with patch('fm_app.club_colors.public_json',side_effect=[search,{'team':{'id':'38','color':'8a2035','alternateColor':'ffcc00'}}]) as fetch:
            result=espn('Bradford City')
        self.assertEqual(result['primary'],'#8a2035');self.assertEqual(fetch.call_count,2)
        self.assertNotIn('private',str(fetch.call_args_list))
        with self.assertRaises(ValueError):public_json('http://127.0.0.1/secrets')
        row['defaultLeagueSlug']='../../private'
        with patch('fm_app.club_colors.public_json',return_value=search) as fetch:
            self.assertIsNone(espn('Bradford City'));self.assertEqual(fetch.call_count,1)

    def test_cache_survives_restart_and_separates_clubs(self):
        with patch('fm_app.club_colors.espn',return_value=self.result) as fetch:
            first=ClubColors(self.root).lookup(self.data)
            again=ClubColors(self.root).lookup(self.data)
            self.assertEqual(fetch.call_count,1);self.assertTrue(again['cached'])
            ClubColors(self.root).lookup({**self.data,'club_uid':999})
            self.assertEqual(fetch.call_count,2)
        self.assertEqual(first['primary'],again['primary'])

    def test_expired_colors_survive_outage(self):
        store=ClubColors(self.root)
        with patch('fm_app.club_colors.espn',return_value=self.result):store.lookup(self.data)
        with store.lock:
            for row in store.cache.values():row['expires_at']=0;row['checked_at']=time.time()-100
        with patch('fm_app.club_colors.espn',side_effect=OSError('offline')),patch('fm_app.club_colors.sportsdb',side_effect=OSError('offline')):
            result=store.lookup(self.data,True)
        self.assertEqual(result['primary'],self.result['primary']);self.assertTrue(result['stale'])

    def test_requests_for_same_club_are_coalesced(self):
        store=ClubColors(self.root);started=threading.Event();release=threading.Event()
        def fetch(query,gender,aliases):started.set();release.wait(5);return self.result
        with patch('fm_app.club_colors.espn',side_effect=fetch) as provider,ThreadPoolExecutor(max_workers=3) as pool:
            first=pool.submit(store.lookup,self.data);self.assertTrue(started.wait(3))
            others=[pool.submit(store.lookup,self.data) for _ in range(2)]
            release.set();results=[f.result(timeout=5) for f in [first,*others]]
        self.assertEqual(provider.call_count,1);self.assertTrue(all(r['status']=='found' for r in results))

    def test_mens_and_womens_clubs_with_same_name_do_not_mix(self):
        men={'sport':'soccer','displayName':'Bradford City','uid':'s:600~t:38','defaultLeagueSlug':'eng.3','subtitle':'English League One'}
        women={**men,'uid':'s:600~t:21230','defaultLeagueSlug':'eng.w.fa','subtitle':"English Women's FA Cup"}
        search={'results':[{'type':'team','contents':[men,women]}]}
        with patch('fm_app.club_colors.public_json',side_effect=[search,{'team':{'id':'38','color':'8a2035','alternateColor':'ffcc00'}}]) as fetch:
            self.assertIsNotNone(espn('Bradford City','men'))
            self.assertTrue(fetch.call_args.args[0].endswith('/eng.3/teams/38'))
        with patch('fm_app.club_colors.public_json',return_value=search):
            self.assertIsNone(espn('Bradford City'))


if __name__=='__main__':unittest.main()
