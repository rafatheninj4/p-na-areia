"""Escreve Assets/Art/Ambiente/Modelos/materiais.json, a aparência de cada material do cenário.
Uso: python Tools/Blender/ambiente/lista_materiais.py > Assets/Art/Ambiente/Modelos/materiais.json"""
import json
I=[]
def M(nome,cor=(1,1,1),tex="",normal="",forca=1.0,liso=.2,metal=0.0,recorte=0.0,dupla=False,alfa=1.0,emissao=(0,0,0),texEmissao="",noite=False):
    I.append(dict(nome=nome,cor=list(cor),tex=tex,normal=normal,forca=forca,liso=liso,metal=metal,recorte=recorte,dupla=dupla,alfa=alfa,emissao=list(emissao),texEmissao=texEmissao,noite=noite))
M("Bola",tex="BolaCor.jpg",normal="BolaNormal.png",liso=.42)
M("Metal",(.78,.79,.80),liso=.62,metal=.9); M("MetalPintado",(.86,.87,.87),liso=.5); M("Borracha",(.075,.075,.08),liso=.25)
M("PadPoste",(.06,.20,.52),"LonaCor.jpg","LonaNormal.png",.6,.38); M("FitaBranca",(.92,.92,.90),liso=.3); M("FitaAmarela",(.90,.68,.10),liso=.2); M("AntenaVermelha",(.80,.07,.06),liso=.45)
M("FitaRede",tex="FitaCor.jpg",normal="FitaNormal.png",liso=.25); M("MalhaRede",tex="RedeMalha.png",normal="RedeNormal.png",liso=.2,recorte=.35,dupla=True); M("Corda",(.80,.78,.70),liso=.15)
M("Concreto",(.66,.64,.61),"RebocoCor.jpg","RebocoNormal.png",.8,.12); M("Lampada",(.95,.95,.92),liso=.8,emissao=(1.0,.93,.80),noite=True)
M("Tronco",tex="TroncoCor.jpg",normal="TroncoNormal.png",liso=.12); M("Bainha",(.42,.33,.20),"PalhaCor.jpg","PalhaNormal.png",.6,.1); M("Coco",(.36,.50,.16),liso=.45)
M("Folha",(1,1,1),"FolhaCor.png","FolhaNormal.png",.6,.38,recorte=.4,dupla=True); M("FolhaSeca",(1.0,.72,.45),"FolhaCor.png","FolhaNormal.png",.6,.15,recorte=.4,dupla=True); M("Capim",(.30,.44,.17),liso=.25,dupla=True)
for n,c in (("LonaA",(.96,.96,.93)),("LonaB",(.90,.24,.12))): M(n,c,"LonaCor.jpg","LonaNormal.png",.5,.15,dupla=True)
M("LonaListra",(.10,.36,.66),"LonaCor.jpg","LonaNormal.png",.6,.15,dupla=True)
M("PlasticoBranco",(.92,.92,.90),liso=.55); M("PlasticoAzul",(.05,.27,.62),liso=.5); M("PlasticoLaranja",(.92,.38,.06),liso=.4); M("PranchaA",(.98,.80,.16),liso=.8)
M("Madeira",(.92,.90,.88),"MadeiraCor.jpg","MadeiraNormal.png",1,.22); M("MadeiraClara",(1.25,1.18,1.05),"MadeiraCor.jpg","MadeiraNormal.png",.8,.28); M("MadeiraAzul",(.22,.62,1.45),"MadeiraCor.jpg","MadeiraNormal.png",.8,.3); M("MadeiraVermelha",(1.35,.50,.42),"MadeiraCor.jpg","MadeiraNormal.png",.8,.3)
M("Palha",tex="PalhaCor.jpg",normal="PalhaNormal.png",liso=.08); M("Lousa",(.06,.07,.07),liso=.2); M("VidroVerde",(.05,.32,.12),liso=.9); M("VidroAmbar",(.40,.18,.04),liso=.9); M("BandeiraVerde",(.10,.55,.25),"LonaCor.jpg","LonaNormal.png",.5,.15,dupla=True)
M("Calcadao",tex="CalcadaoCor.jpg",normal="CalcadaoNormal.png",liso=.3); M("Asfalto",tex="AsfaltoCor.jpg",normal="AsfaltoNormal.png",liso=.15); M("Ciclovia",(2.6,1.05,.72),"AsfaltoCor.jpg","AsfaltoNormal.png",.6,.15)
for n,c in (("RebocoClaro",(.93,.91,.87)),("RebocoCreme",(.90,.80,.63)),("RebocoAreia",(.80,.66,.52)),("RebocoAzul",(.62,.71,.78)),("RebocoCinza",(.60,.61,.62))): M(n,c,"RebocoCor.jpg","RebocoNormal.png",.5,.15)
for k in "ABC": M("Janelas"+k,tex=f"Janelas{k}Cor.jpg",liso=.78,emissao=(1.6,1.4,1.1),texEmissao=f"Janelas{k}Luz.jpg",noite=True)
M("VidroVaranda",(.55,.70,.72),liso=.9,alfa=.35,dupla=True); M("VidroCarro",(.05,.06,.07),liso=.92); M("PinturaCarro",(.70,.71,.73),liso=.82,metal=.3); M("Vela",(.97,.96,.92),"LonaCor.jpg",liso=.1,dupla=True)
for n in ("MorroPao","MorroDois","Serra","Ilha"): M(n,tex=n+"Cor.jpg",liso=.06)
for g in ("F1","F2","M1","M2"):                                               # gente na praia: uma textura pronta por visual (torcida.py)
    for n in range(5): M(f"Banhista{g}_{n}",(1,1,1),f"Banhista{g}_{n}.jpg",liso=.3,dupla=True)
    M("Banhista"+g,(1,1,1),f"Banhista{g}_0.jpg",liso=.3,dupla=True)
M("SetaJogador",(1,.80,.08),liso=.5); M("Canga",(.95,.55,.20),"LonaCor.jpg","LonaNormal.png",.6,.1,dupla=True)
print("{\"itens\": [\n"+",\n".join(json.dumps(i) for i in I)+"\n]}")
