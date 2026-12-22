import sys,time,torch,numpy as np
sys.path[:0]=['/opt/tsg/stub','/opt/tsg/src']
from PIL import Image
from triposg.pipelines.pipeline_triposg import TripoSGPipeline
rgba,seed,tok,steps,out=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),int(sys.argv[4]),sys.argv[5]
torch.set_num_threads(4)
im=Image.open(rgba); a=np.array(im)[...,3]>128; ys,xs=np.where(a)
x0,x1,y0,y1=xs.min(),xs.max()+1,ys.min(),ys.max()+1; h=max(y1-y0,x1-x0); s=int(h*1.2)
c=Image.new('RGB',(s,s),'white'); cr=im.crop((x0,y0,x1,y1)); c.paste(cr.convert('RGB'),((s-cr.width)//2,(s-cr.height)//2),cr.getchannel('A'))
c.save(out+'.in.png')
p=TripoSGPipeline.from_pretrained('/opt/tsg/w',torch_dtype=torch.bfloat16); print('carregado',flush=True)
class Pronto(Exception): pass
t0=time.time()
def cb(pipe,i,t,k):
    if i<2 or i%10==9: print(i,round(time.time()-t0,1),flush=True)
    if i==steps-1:
        torch.save(k['latents'].float(),out+'.pt'); raise Pronto
    return k
try: p(image=c,num_inference_steps=steps,num_tokens=tok,guidance_scale=7.0,generator=torch.Generator().manual_seed(seed),callback_on_step_end=cb)
except Pronto: print('ok',time.time()-t0)
