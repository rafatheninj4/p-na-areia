# Gerador de atletas em 3D (imagem para modelo)

Transforma a arte de um personagem em modelo com textura e esqueleto, sem custo, só com CPU (testado com 4 núcleos e 15 GB).

1. **Arte**: frente e costas de corpo inteiro em pose A, mais o rosto de perto (`ArtSource/Characters/Piloto/arte_*.png`).
2. `masc.py`: recorta o personagem do fundo.
3. `dif.py`: [TripoSG](https://github.com/VAST-AI-Research/TripoSG) (licença MIT) em bfloat16 na CPU, cerca de 8 min por peça. Corpo e cabeça são gerados separados, porque a cabeça precisa de mais detalhe. Salva o resultado latente (`*_latente.pt`, já guardado aqui).
4. `geo.py`: malha densa a partir do latente. `cabeca_cor.py` e `unir.py`: arruma os olhos e une a cabeça ao corpo.
5. `leve.py` e `ao.py`: malha leve (37 mil triângulos), UV e mapas de relevo e sombra (Blender).
6. `pintar.py` (usa `cor.py`): pele e cabelo vêm das artes, sem os reflexos pintados. A roupa vira cor lisa por região, costurada pelas laterais, e sai também a `Corpo_mascara.png`, que o jogo usa para a cor do time.
7. `monta.py`, `juntas.py`, `esqueleto.py`, `exporta.py`: materiais, esqueleto `mixamorig:*` e FBX. `pose.py` e `ver.py` são as prévias.

Os scripts de `piloto/` usam a pasta de trabalho `/opt/tsg` (`src` = repositório do TripoSG, `w` = pesos, `run` = estes arquivos).
As posições das juntas, da linha do cabelo e do corte do pescoço são deste personagem: um novo precisa de novos números.

## Atleta feminina (`atleta_f/`, pasta de trabalho `/opt/tsg/f`)

Mesmas etapas, com três melhorias que valem para os próximos:
- `ajusta.py` encaixa a silhueta da malha na arte antes de tudo, então o corpo sai com as proporções desenhadas.
- `cabeca_cor.py` calcula sozinho o encaixe da cabeça no corpo (`encaixe.json`), porque o rosto é um recorte ampliado 3,5x da arte de frente.
- O dourado das pontas do coque sai do relevo da malha (partes salientes).

`*_mascara.png`: vermelho = cor da dupla, verde = detalhe, azul = pele. O jogo usa isso em `AtletaVisual.PintarAtletaPronto`.

`gerar_3d.py` é a alternativa pelo TRELLIS.2 online, que exige Hugging Face PRO.
Não usar o RMBG-1.4 que vem no exemplo do TripoSG: a licença dele não permite uso comercial.

## Plateia e banhistas

`Tools/Blender/ambiente/torcida.py` transforma os dois atletas prontos em gente de praia leve (~5 mil triângulos, sem esqueleto): 9 poses, com o cabelo do atleta ou boné, e 5 combinações de pele, roupa e cabelo por corpo (lista `LOOKS`). Rode de novo sempre que os FBX dos atletas mudarem.
