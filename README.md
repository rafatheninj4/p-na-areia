# Pé na Areia

Jogo 3D de futevôlei realista e online ("um FIFA de futevôlei"), feito em Unity 6.

Plano do projeto: [Pé na Areia: plano inicial](https://claude.ai/artifact/NLotqkajDKAU8WdaEMaUTd)

## Status: Fase 1 (protótipo)

O objetivo da Fase 1 é responder uma pergunta: **o toque na bola é gostoso?**
Por isso tudo aqui usa formas simples (cápsula, esfera, cubos). Modelos e animações vêm na Fase 4.

O que já existe:

- Física da bola própria (gravidade, arrasto do ar, efeito/topspin, quique amortecido na areia, rede).
- Cálculo do toque: cada toque escolhe um alvo e a bola sai com a velocidade certa para chegar lá.
- Atleta com movimento "pesado" na areia, corrida com stamina e pulo de ataque.
- Toques: domínio (pé, coxa ou peito, conforme a altura), levantamento, cabeçada, ataque e saque com barra de força.
- Qualidade do toque: tocar na altura e distância certas deixa a bola mais precisa.
- Regras: até 3 toques por lado e dois toques seguidos é falta (desligado no treino solo).
- Modo treino: recepção (um lançador joga a bola) e saque, com placar, sequência e marca de onde a bola vai cair.

## Como abrir

1. Instale o **Unity Hub** e o **Unity 6000.7.0f1** (a versão está em `ProjectSettings/ProjectVersion.txt`).
2. Clone este repositório.
3. No Unity Hub: **Add → Add project from disk** e escolha a pasta do repositório.
4. Abra o projeto, dê dois cliques em `Assets/Scenes/Treino` e aperte **Play**.

O Input System e o Test Framework já estão no `Packages/manifest.json`.
Se a cena sumir ou quebrar, recrie com o menu **Pé na Areia → Criar cena de treino**.

## Controles

| Ação | Teclado | Gamepad |
| --- | --- | --- |
| Mover / mirar | WASD ou setas | Analógico esquerdo |
| Correr | Shift | RT |
| Dominar (pé, coxa, peito) | J | A |
| Levantar | K | X |
| Cabecear | L | Y |
| Atacar (pula perto da rede) / Sacar (segure e solte) | Espaço | B |
| Trocar entre treino de recepção e de saque | R | Start |
| Recomeçar a jogada | Backspace | Select |

Dica: aperte o botão um pouquinho antes da bola chegar; o jogo guarda o comando por 0,25 s.
A direção que você segura na hora do toque é a mira.

## Testes

Window → General → Test Runner → aba **EditMode** → Run All.
Os testes cobrem a física da bola, o cálculo dos toques e as regras de 3 toques.

## Organização

```
Assets/
  Scripts/Core/       Física, toques e regras. Sem MonoBehaviour: vai ser reaproveitado no servidor online.
  Scripts/Gameplay/   Componentes da cena: bola, atleta, câmera de TV, modo treino.
  Editor/             Gerador da cena de treino (menu "Pé na Areia").
  Tests/EditMode/     Testes automáticos.
```

## Ajustando a sensação de jogo

Quase tudo dá para ajustar no Inspector sem mexer em código:

- **Atleta:** velocidade, aceleração na areia, pulo, alcance, velocidade do ataque.
- **Bola:** gravidade, arrasto, efeito, quique na areia.
- **Modo treino:** altura das bolas do lançador e tempo entre jogadas.
