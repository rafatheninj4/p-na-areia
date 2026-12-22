# Licenças dos assets de arte

Registre aqui a origem e a licença de todo asset importado no projeto.

| Asset | Onde está | Origem | Licença |
| --- | --- | --- | --- |
| Corpos base (malha, esqueleto, pesos) | `Assets/Art/Characters/Base/` | Gerados com [MPFB 2.0.17](https://extensions.blender.org/add-ons/mpfb/) (MakeHuman para Blender) | Malha e alvos do MakeHuman: CC0 |
| Peles, olhos, sobrancelhas, cílios, cabelos | `Assets/Art/Characters/Base/`, `Assets/Art/Characters/Hair/` | Pacote [MakeHuman system assets](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) | CC0 |
| Clipes de animação humanoide (parado, andar, trote, sprint, pulo, dança) | `Assets/Art/Animacoes/UAL1_Standard.fbx` | [Universal Animation Library](https://quaternius.itch.io/universal-animation-library) (Standard), de Quaternius, baixado do itch.io oficial em 2026-12-10 | CC0 |
| Clipes de animação humanoide da biblioteca 2 (comemorações, reações, idles) | `Assets/Art/Animacoes/UAL2_Standard.fbx` | [Universal Animation Library 2](https://quaternius.itch.io/universal-animation-library-2) (Standard), de Quaternius, baixado do itch.io oficial em 2026-12-11 | CC0 |
| Modelos do cenário: bola, rede, postes, coqueiros, guarda-sóis, cadeiras, quiosque, posto, prédios, morros, barcos | `Assets/Art/Ambiente/Modelos/` | Gerados por código (`Tools/Blender/ambiente/modelos.py`) | Próprios do projeto |
| Banhistas | `Assets/Art/Ambiente/Modelos/Banhista*.fbx` | Gerados por código (`Tools/Blender/ambiente/torcida.py`) a partir de `Piloto_M.fbx` e `Piloto_F.fbx` | Derivados dos dois atletas desta lista (arte do Canva + TripoSG) |
| Texturas do cenário | `Assets/Art/Ambiente/Texturas/` | Geradas por código (`Tools/Blender/ambiente/texturas.py`) | Próprias do projeto |
| Areia, céu, mar e pegadas | `Assets/Art/Ambiente/Shaders/` | Shaders próprios (`PeNaAreia/Areia`, `Ceu`, `Mar`, `Carimbo`) | Próprios do projeto |
| Uniformes (top, biquíni, short), trama do tecido, relevo e brilho da pele | `Assets/Art/Characters/Base/` | Gerados por código (`Tools/Blender/acabar_atletas.py`, `realce_corpo.py`) | Próprios do projeto |
| Arte do atleta-piloto (referência, não vai no jogo) | `ArtSource/Characters/Piloto/` | Imagem gerada por IA no Canva em 2026-12-21, personagem inventado | [Termos de IA do Canva](https://www.canva.com/policies/ai-product-terms/) |
| Atleta-piloto 3D | `Assets/Art/Characters/Base/Piloto_M.fbx` | Gerado da arte acima com [TripoSG](https://github.com/VAST-AI-Research/TripoSG) (`Tools/Gerador3D/`) | Gerador com licença MIT |
| Atleta feminina 3D | `Assets/Art/Characters/Base/Piloto_F.fbx` | Arte original em `ArtSource/Characters/Atleta_F/` (Canva, gerada por IA) levada para 3D com [TripoSG](https://github.com/VAST-AI-Research/TripoSG) | Personagem inventada; gerador com licença MIT |
| Roupa íntima usada só como molde na malha original | `ArtSource/Characters/Base/` | Pacote [underwear01](https://static.makehumancommunity.org/assets/assetpacks.html) (autor: Wolgade) | CC0 |

O software MPFB é GPL e o MakeHuman é AGPL, mas a licença do software não se aplica aos modelos exportados
([licença do MakeHuman](https://static.makehumancommunity.org/about/license.html)).

Regras:
- Nada de marcas reais (patrocinadores, bolas oficiais) nem rosto de atletas famosos.
- Arquivos-fonte de pacotes pagos da Asset Store não vão para o repositório.
