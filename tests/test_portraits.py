import json,hashlib,unittest
from pathlib import Path
from tempfile import TemporaryDirectory
from PIL import Image,ImageDraw,ImageFont
from fm_app.portraits import prepare,read_ids,load_image,MODELS
class PortraitTests(unittest.TestCase):
 def test_models_match_manifest(self):
  for item in json.loads((MODELS/'manifest.json').read_text(encoding='utf-8')):
   with self.subTest(file=item['file']):self.assertEqual(hashlib.sha256((MODELS/item['file']).read_bytes()).hexdigest(),item['sha256'])
 def test_manual_crop_preserves_input_and_alpha(self):
  with TemporaryDirectory() as tmp:
   root=Path(tmp);source=root/'source.png';Image.new('RGBA',(600,800),(10,80,20,90)).save(source);before=source.read_bytes()
   r=prepare({'photo':str(source),'detect':False,'zoom':1.5},root);result=Image.open(r['preview']);self.assertEqual(result.size,(512,512));self.assertEqual(result.getextrema()[3],(90,90));self.assertEqual(source.read_bytes(),before)
 def test_no_face_requires_explicit_manual_mode(self):
  with TemporaryDirectory() as tmp:
   source=Path(tmp)/'source.png';Image.new('RGB',(100,100),'white').save(source)
   with self.assertRaisesRegex(ValueError,'único rostro'):prepare({'photo':str(source)},tmp)
 def test_local_background_model_produces_a_real_alpha_matte(self):
  with TemporaryDirectory() as tmp:
   source=Path(tmp)/'subject.png';image=Image.new('RGB',(400,600),'white');draw=ImageDraw.Draw(image);draw.ellipse((130,40,270,210),fill=(160,100,70));draw.rounded_rectangle((80,200,320,590),radius=50,fill=(25,70,130));image.save(source)
   r=prepare({'photo':str(source),'detect':False,'remove_background':True},tmp)
   with Image.open(r['preview']) as result:
    lo,hi=result.getextrema()[3];self.assertLess(lo,50);self.assertGreater(hi,200)
 def test_invalid_crop_is_rejected(self):
  with TemporaryDirectory() as tmp:
   source=Path(tmp)/'source.png';Image.new('RGB',(100,100),'white').save(source)
   with self.assertRaises(ValueError):prepare({'photo':str(source),'detect':False,'zoom':float('nan')},tmp)
 def test_ocr_reads_id_from_synthetic_capture_offline(self):
  with TemporaryDirectory() as tmp:
   source=Path(tmp)/'capture.png';image=Image.new('RGB',(1100,180),'white');draw=ImageDraw.Draw(image);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',52);draw.text((30,50),'Player ID: 2000468148',font=font,fill='black');image.save(source)
   result=read_ids(source);self.assertIn('2000468148',[r['id'] for r in result['ids']])
if __name__=='__main__':unittest.main()
