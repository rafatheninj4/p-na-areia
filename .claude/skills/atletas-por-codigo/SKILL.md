---
name: atletas-por-codigo
description: Use ao criar, mudar ou consertar os atletas 3D do Pé na Areia (corpo, pele, tom de pele, uniforme, cabelo) com Blender por código e levar para o Unity.
---

# Atletas do Pé na Areia por código (Blender + Claude)

Técnica: nada é modelado à mão nem baixado pronto. Cada detalhe do boneco sai de um script Python do
Blender que pode ser rodado de novo a qualquer hora, do zero, e dá sempre o mesmo resultado. Para mudar
um boneco, muda-se o script (um número, uma regra), não o arquivo .blend.

## Pipeline

1. **Corpo base** — `Tools/Blender/gerar_atletas.py` (precisa do MPFB no PC do Rafael):
   corpo MakeHuman, olhos, sobrancelha, cílios, cabelos e esqueleto `mixamo_unity` → `Assets/Art/Characters/Base/Atleta_<M|F>.fbx`.
2. **Acabamento** — `Tools/Blender/acabar_atletas.py` (não precisa do MPFB; roda no PC ou na nuvem). Parte sempre do
   FBX original guardado em `ArtSource/Characters/Base/`, então pode rodar quantas vezes quiser:
   - músculos: `realce_corpo.py` esculpe leve a malha e assa as marcas no normal; também faz vermelhidão, sardas, areia nos
     pés e joelhos e o brilho de suor (`pele_<id>_brilho.png`, lisura no alfa);
   - homens usam short solto (`regiao_short`, `folga_short`); detalhes brancos são o material `Detalhe_Branco`, que o jogo não tinge;
   - `prender_na_cabeca`: olhos, sobrancelhas e cílios saem do MakeHuman sem peso e ficariam parados no ar;
   - pele neutra: tira o tom da textura do MakeHuman e guarda só o detalhe; o jogo aplica o tom
     (`TonsDePele.Multiplicadores` em `Assets/Scripts/Core/Aparencia.cs`);
   - manchas e poros procedurais (ruído no espaço do objeto) assados em `pele_<id>_albedo.png` e `pele_<id>_normal.png`;
   - uniforme gerado do próprio corpo: campo com sinal define a região (top, biquíni, short), a malha do
     corpo é copiada, refinada, cortada, alisada, afastada 4–5 mm e ganha espessura; herda os pesos do esqueleto.
2b. **Cabelo** — `Tools/Blender/gerar_cabelos.py`: mechas (tiras com textura de fios desenhada por código) por cima do
   cabelo MakeHuman, que fica guardado em `ArtSource/Characters/Hair/` para poder rodar de novo.
3. **Prévia** — `Tools/Blender/previa_atletas.py -- <pasta dos FBX> <saida.png> [grupo|rosto|uniforme|corpo]`
   monta como o jogo (tom multiplicando a pele, cor da dupla no uniforme) e renderiza em Cycles CPU.
4. **Unity** — `Assets/Editor/AtletaImportSettings.cs` importa: Humanoid, `*_normal.png` vira mapa normal e
   é ligado no material `.body`. Subir `GetVersion()` quando mudar algo que exija reimportar.

## Como rodar

- PC do Rafael: `"C:\Program Files\Blender Foundation\Blender 4.5\blender.exe" -b --python Tools/Blender/acabar_atletas.py`
- Nuvem/Linux sem Blender instalado: `uv venv -p 3.11 v && uv pip install -p v/bin/python "bpy==4.5.*"`, depois
  `v/bin/python Tools/Blender/acabar_atletas.py -- F M`.
- Se rodar o `gerar_atletas.py` de novo (corpo novo), copie o FBX e a pasta `.fbm` para `ArtSource/Characters/Base/` antes do acabamento.

## Regras que o Unity espera (não quebrar)

- Nomes: material do corpo termina em `.body`; peças do uniforme começam com `Uniforme_` (o jogo tinge por isso);
  objetos `Uniforme_Top` / `Uniforme_Baixo`; ossos `mixamorig:*`.
- Esqueleto não pode mudar: depois de exportar, comparar as matrizes dos ossos com o FBX anterior (diferença < 1e-4).
- Textura da pele é a base mais clara da paleta (multiplicador `0xFFFFFF`); nunca assar tom escuro nela.
- Exportar com `path_mode="RELATIVE"` e as texturas em `Atleta_<id>.fbm/`.
- Orçamento: ~35 mil triângulos por atleta (o PC do Rafael tem vídeo integrado).

## Armadilhas já encontradas

- O MakeHuman apaga a pele que fica sob a roupa original (seios, faixa das costas, fenda nas costas).
  Copiar faces do corpo herda esses buracos: `reconstruir_buracos` refaz a superfície num mapa (ângulo, altura).
- `Solidify` com `use_even_offset=True` gera espinhos de quase 1 m em vértices degenerados: deixar desligado.
- Cortar a roupa face a face pelo vértice dá borda serrilhada: refinar antes, cortar pelo centro da face e relaxar a borda.
- Faixa fina cortada por um campo só (`largura - abs(z)`) sai serrilhada: passar cada borda como um campo separado na tupla.
- `materials.clear()` zera o índice de material das faces: guardar e devolver.
- Fora do Play, `SampleAnimation` vira o corpo ao contrário: chamar `AtletaVisual.AlinharFrente()` depois.
- Ready Player Me encerrou em 2026: não usar.

## Ao terminar uma mudança

Renderizar `grupo`, `rosto` e `uniforme` (frente e costas), olhar as imagens, conferir o esqueleto e
mostrar ao Rafael antes/depois. Ele não usa Blender: tudo que exigir ajuste manual deve virar parâmetro no script.
