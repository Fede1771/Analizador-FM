"""Exercise the distributed portrait worker without using any personal images."""
import argparse,json,os,subprocess,sys
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont

def main():
    p=argparse.ArgumentParser();p.add_argument('--backend',type=Path,required=True);p.add_argument('--output',type=Path,required=True);args=p.parse_args()
    root=args.output.resolve();root.mkdir(parents=True,exist_ok=True);checks=[]
    photo=root/'synthetic-subject.png';image=Image.new('RGB',(400,600),'white');draw=ImageDraw.Draw(image);draw.ellipse((130,40,270,210),fill=(160,100,70));draw.rounded_rectangle((80,200,320,590),radius=50,fill=(25,70,130));image.save(photo)
    capture=root/'synthetic-id.png';image=Image.new('RGB',(1100,180),'white');draw=ImageDraw.Draw(image);draw.text((30,50),'Player ID: 2000468148',font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',52),fill='black');image.save(capture)
    before=photo.read_bytes()
    def run(name,body):
        folder=root/name;folder.mkdir(exist_ok=True);job=folder/'job.json';job.write_text(json.dumps(body),encoding='utf-8');result=subprocess.run([str(args.backend.resolve()),'--graphics-job',str(job)],timeout=90,capture_output=True,creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0))
        value=json.loads((folder/'result.json').read_text(encoding='utf-8'));return result,value
    code,result=run('portrait',{'photo':str(photo),'detect':False,'remove_background':True})
    assert code.returncode==0 and result['ok'],result
    with Image.open(result['preview']) as out:
        assert out.size==(512,512) and out.mode=='RGBA';lo,hi=out.getextrema()[3];assert lo<50 and hi>200
    checks.append('Local alpha matte, manual crop and 512px PNG')
    code,result=run('ocr',{'action':'ocr','screenshot':str(capture)})
    assert code.returncode==0 and result['ok'] and '2000468148' in [x['id'] for x in result['ids']],result
    checks.append('OCR reads a known synthetic ID using packaged models')
    code,result=run('no-face',{'photo':str(photo),'detect':True})
    assert code.returncode!=0 and result['ok'] is False,result
    checks.append('Ambiguous or unrecognized face requires manual framing')
    assert before==photo.read_bytes();checks.append('Original image preserved')
    report={'passed':True,'syntheticDataOnly':True,'checks':checks};(root/'graphics-smoke.json').write_text(json.dumps(report,indent=2),encoding='utf-8');print(json.dumps(report))
if __name__=='__main__':main()
