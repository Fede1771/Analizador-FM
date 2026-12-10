"""Local portrait worker. All generated artifacts stay beside the explicit job file."""
import json,math,re,sys
from pathlib import Path
import numpy as np
from PIL import Image,ImageOps
MODELS=Path(__file__).parent/'data/models'
Image.MAX_IMAGE_PIXELS=24_000_000

def load_image(path):
    p=Path(path)
    if not p.is_file() or p.stat().st_size>30*1024*1024:raise ValueError('Elegí una imagen local de hasta 30 MiB.')
    with Image.open(p) as original:
        if original.width*original.height>24_000_000:raise ValueError('La imagen supera 24 megapíxeles.')
        return ImageOps.exif_transpose(original).convert('RGBA')

def read_ids(path):
    import onnxruntime as ort
    ort.disable_telemetry_events()
    from rapidocr import RapidOCR
    image=load_image(path).convert('RGB');image.thumbnail((2400,2400))
    engine=RapidOCR(params={
      'Det.model_path':str(MODELS/'ocr/PP-OCRv6_det_small.onnx'),
      'Cls.model_path':str(MODELS/'ocr/ch_ppocr_mobile_v2.0_cls_mobile.onnx'),
      'Rec.model_path':str(MODELS/'ocr/PP-OCRv6_rec_small.onnx'),
      'Global.log_level':'error','EngineConfig.onnxruntime.intra_op_num_threads':2,'EngineConfig.onnxruntime.inter_op_num_threads':1})
    result=engine(np.array(image)[:,:,::-1]);texts=result.txts or [];scores=result.scores if result.scores is not None else []
    candidates=[]
    for text,score in zip(texts,scores):
        for uid in re.findall(r'(?<!\d)[1-9]\d{3,11}(?!\d)',text):
            if uid not in [x['id'] for x in candidates]:candidates.append({'id':uid,'confidence':round(float(score),3),'text':text[:160]})
    return {'ids':candidates,'message':'Son sugerencias OCR. Confirmá el ID en FM antes de guardar.'}

def prepare(job,directory):
    import cv2
    image=load_image(job['photo']);image.thumbnail((2048,2048));w,h=image.size
    scale=float(job.get('zoom',1));x=float(job.get('x',.5));y=float(job.get('y',.5))
    if not all(math.isfinite(v) for v in (scale,x,y)) or not 1<=scale<=3 or not 0<=x<=1 or not 0<=y<=1:raise ValueError('Encuadre inválido.')
    centre=(w*x,h*y);side=min(w,h)/scale;detected=False
    if job.get('detect',True):
        detector=cv2.FaceDetectorYN.create(str(MODELS/'face_detection_yunet_2023mar.onnx'),'',(w,h),score_threshold=.85)
        _,faces=detector.detect(np.array(image.convert('RGB'))[:,:,::-1])
        if faces is None or len(faces)!=1:raise ValueError('Se necesita un único rostro reconocible. Desactivá detección automática para encuadrar manualmente.')
        fx,fy,fw,fh=faces[0][:4];side=min(w,h,max(fw*2.1,fh*1.9)/scale);centre=(float(fx+fw/2+(x-.5)*w),float(fy+fh*.65+(y-.5)*h));detected=True
    if job.get('remove_background',False):
        import onnxruntime as ort
        ort.disable_telemetry_events()
        opts=ort.SessionOptions();opts.intra_op_num_threads=2;opts.inter_op_num_threads=1
        session=ort.InferenceSession(str(MODELS/'u2netp.onnx'),sess_options=opts,providers=['CPUExecutionProvider'])
        rgb=np.array(image.convert('RGB').resize((320,320),Image.Resampling.LANCZOS),dtype=np.float32)/255
        inp=((rgb-np.array([.485,.456,.406],dtype=np.float32))/np.array([.229,.224,.225],dtype=np.float32)).transpose(2,0,1)[None]
        mask=session.run(None,{session.get_inputs()[0].name:inp})[0][0,0];lo,hi=float(mask.min()),float(mask.max())
        if hi-lo<1e-6:raise ValueError('No se pudo separar el fondo de la imagen. Probá otra foto o conservá el fondo.')
        alpha=Image.fromarray(np.clip((mask-lo)/(hi-lo)*255,0,255).astype(np.uint8)).resize(image.size,Image.Resampling.LANCZOS)
        # Preserve transparency already present in the input.
        alpha=Image.fromarray(np.minimum(np.asarray(alpha),np.asarray(image.getchannel('A'))));image.putalpha(alpha)
    left=max(0,min(w-side,centre[0]-side/2));top=max(0,min(h-side,centre[1]-side/2))
    image=image.crop((round(left),round(top),round(left+side),round(top+side))).resize((512,512),Image.Resampling.LANCZOS)
    target=Path(directory)/'portrait.png';image.save(target)
    return {'preview':str(target),'detected':detected,'size':512,'message':'Revisá el encuadre y confirmá el ID. La ampliación por interpolación no recupera detalle perdido.'}

def main(path):
    path=Path(path).resolve();result=path.parent/'result.json'
    try:
        job=json.loads(path.read_text(encoding='utf-8-sig'))
        value=read_ids(job['screenshot']) if job.get('action')=='ocr' else prepare(job,path.parent)
        result.write_text(json.dumps({'ok':True,**value},ensure_ascii=False),encoding='utf-8');return 0
    except Exception as error:
        result.write_text(json.dumps({'ok':False,'error':str(error)},ensure_ascii=False),encoding='utf-8');return 1
