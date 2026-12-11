# Regras para agentes de IA (Codex, OpenBot, Claude e outros)

Este arquivo é lido automaticamente pelo **Codex** e serve de regra para qualquer agente que mexa neste repositório.
Se você é um agente: leia tudo antes de começar.

## O projeto

- **Pé na Areia**: jogo 3D de futevôlei realista e online ("um FIFA de futevôlei").
- Engine: **Unity 6000.7.0f1** (versão em `ProjectSettings/ProjectVersion.txt`). Não troque a versão.
- O dono do projeto é iniciante e fala **português**. Escreva commits, PRs, comentários de PR e textos do jogo em português, em linguagem simples.

## Onde fica cada coisa

| Pasta | O que tem |
|---|---|
| `Assets/Scripts/Core` | Regras e física **puras** (sem `MonoBehaviour`, sem `UnityEngine` além de tipos matemáticos). Vão ser reaproveitadas no servidor online. Não coloque código de cena aqui. |
| `Assets/Scripts/Gameplay` | Componentes de cena: atleta, bola, bots, câmera, modos de treino e partida. |
| `Assets/Scripts/UI` | Menus em UI Toolkit, criados por código. |
| `Assets/Scripts/Visual` | Visual dos atletas e da praia. |
| `Assets/Editor` | Geradores de cena (`TrainingSceneBuilder`) e de catálogo. As cenas são **geradas por código**: mude o gerador, não edite a `.unity` na mão. |
| `Assets/Tests/EditMode` | Testes automáticos (NUnit). |
| `Tools/Blender`, `ArtSource` | Scripts e fontes dos modelos 3D. |

## Regras de trabalho

1. **Nunca trabalhe direto na `main`.** Crie uma branch, faça commits pequenos e abra um Pull Request.
2. **Todo PR precisa passar nos testes** (veja abaixo). Se mudou regra de jogo em `Core`, escreva ou ajuste um teste.
3. Todo script novo precisa do seu arquivo `.meta` (o Unity gera ao abrir o projeto). Não apague `.meta` de arquivos que continuam existindo.
4. Não faça commit de `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `*.csproj` ou `*.slnx` (já estão no `.gitignore`).
5. **Nunca coloque senha, token ou chave de API em arquivos do repositório.**
6. Não mude números de regra do jogo (pontos por set, troca de lado, toques por lado) sem o dono pedir: são decisões dele.
7. Mudança grande (nova mecânica, troca de pacote, online) precisa de um plano curto no PR antes do código.
8. Ao terminar, atualize o `README.md` se algo que o jogador vê mudou.

## Como rodar os testes (Windows)

Feche o Unity antes, ou use uma cópia separada do projeto (o Unity não abre o mesmo projeto duas vezes).

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -nographics `
  -projectPath "$PWD" -runTests -testPlatform EditMode `
  -testResults "$PWD\Logs\testes.xml" -logFile "$PWD\Logs\testes.log"
```

O resultado fica em `Logs/testes.xml` (procure `result="Passed"` ou `failed="0"`).

Para recriar as cenas pela linha de comando:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -nographics -quit `
  -projectPath "$PWD" -executeMethod PeNaAreia.EditorTools.TrainingSceneBuilder.BuildAll -logFile "$PWD\Logs\cenas.log"
```

## Skills deste repositório

Em `.agents/skills/` há instruções prontas que o Codex e o OpenBot sabem usar:

- `pe-na-areia-testes`: compilar e rodar os testes do Unity e explicar o resultado.
- `pe-na-areia-revisar-pr`: revisar um Pull Request seguindo as regras acima.
