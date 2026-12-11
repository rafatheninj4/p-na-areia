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

## Novo: partida 2x2 com sets (início da Fase 2)

- **Partida 2x2 local:** você + um parceiro bot (time Azul) contra dois bots (time Vermelho).
- **Troca de controle automática:** você sempre controla o atleta do seu time que deve tocar na bola
  (o mesmo atleta não pode tocar duas vezes seguidas). Ele fica com uma marca amarela em cima.
- **Sets:** 1 set de 18 pontos com 2 de diferença, troca de lado a cada 6 pontos, quem pontua saca
  e a dupla reveza o sacador. Dá para mudar no Inspector do objeto `ModoPartida` (ex.: melhor de 3 com desempate de 15).
- **Levantamento mais fácil:** o levantamento mira sozinho na frente da rede, na direção do seu parceiro,
  e depois de apertar o botão o atleta corre sozinho até a bola e toca na altura certa.
  A janela ficou maior (do pé até o peito, com mais alcance) e o erro máximo caiu de 1,2 m para 0,5 m.
- **Assistência em todos os toques:** apertou Dominar, Levantar ou Cabecear com a bola vindo, o atleta vai até ela.
  No ataque, aperte Espaço/B cedo: ele se posiciona e pula na hora certa.
- **Levantamento automático (T / Select):** se quiser, o parceiro levanta sozinho e você só domina e ataca.

## Menus (UI Toolkit)

- **Menu principal** (cena `Menu`): Jogar, Treino, Meu Atleta (em breve), Configurações, Sair. A interface é criada por código
  (`Assets/Scripts/UI`), então não há nada para montar no editor.
- **Jogar:** pontos por set (15/18/21), 1 set ou melhor de 3, dificuldade dos bots, parceiro levanta sozinho. Sala privada e Ranqueado aparecem como "em breve".
- **Configurações** em abas (Q/E ou LB/RB): Jogo, Vídeo, Áudio e Controles (só leitura por enquanto). Ficam salvas sozinhas.
- **Pausa** (Esc ou Start) no treino e na partida: Continuar, Configurações, Reiniciar, Voltar ao menu.
- **Fim de partida:** resultado com Revanche ou Voltar ao menu.
- Navegação por teclado (setas/WASD, Enter, Esc) e gamepad (direcional, A, B). Mouse ainda não.
- No treino, trocar de modo agora é R / direcional para cima (o Start virou pausa).

Para testar: **Pé na Areia → Criar cena do menu** (ou "Criar todas as cenas" pela linha de comando), abra `Assets/Scenes/Menu` e aperte Play.

## Como abrir

1. Instale o **Unity Hub** e o **Unity 6000.7.0f1** (a versão está em `ProjectSettings/ProjectVersion.txt`).
2. Clone este repositório.
3. No Unity Hub: **Add → Add project from disk** e escolha a pasta do repositório.
4. Abra o projeto, dê dois cliques em `Assets/Scenes/Partida2x2` (ou `Treino`) e aperte **Play**.

O Input System e o Test Framework já estão no `Packages/manifest.json`.
Se uma cena sumir ou quebrar, recrie com o menu **Pé na Areia → Criar cena de partida 2x2** (ou **Criar cena de treino**).

## Controles

| Ação | Teclado | Gamepad |
| --- | --- | --- |
| Mover / mirar | WASD ou setas | Analógico esquerdo |
| Correr | Shift | RT |
| Dominar (pé, coxa, peito) | J | A |
| Levantar | K | X |
| Cabecear | L | Y |
| Atacar (pula perto da rede) / Sacar (segure e solte) | Espaço | B |
| Treino: trocar entre recepção e saque | R | Direcional para cima |
| Pausar | Esc | Start |
| Treino: recomeçar a jogada | Backspace | Select |
| Partida: parceiro levanta sozinho (liga/desliga) | T | Select |
| Partida: jogar de novo quando acabar | Enter | Start |

Dica: aperte o botão assim que a bola vier para o seu lado; o atleta vai sozinho até ela.
A direção que você segura na hora do toque é a mira (no levantamento ela só ajusta um pouco).

Na partida, o jogo típico é: **Dominar (J)** a bola que vem do adversário (ela vai para o parceiro),
**Levantar (K)** com o parceiro (ela cai na frente da rede) e **Atacar (Espaço)** com o primeiro atleta.

## Testes

Window → General → Test Runner → aba **EditMode** → Run All.
Os testes cobrem a física da bola, o cálculo dos toques, as regras de 3 toques, o árbitro da jogada,
o placar com sets e a assistência de toque.

## Organização

```
Assets/
  Scripts/Core/       Física, toques e regras. Sem MonoBehaviour: vai ser reaproveitado no servidor online.
  Scripts/Gameplay/   Componentes da cena: bola, atleta, bot, câmera de TV, modo treino e partida 2x2.
  Editor/             Gerador das cenas (menu "Pé na Areia").
  Tests/EditMode/     Testes automáticos.
```

## Ajustando a sensação de jogo

Quase tudo dá para ajustar no Inspector sem mexer em código:

- **Atleta:** velocidade, aceleração na areia, pulo, alcance, velocidade do ataque.
- **Bola:** gravidade, arrasto, efeito, quique na areia.
- **Modo treino:** altura das bolas do lançador e tempo entre jogadas.
- **Modo partida:** pontos por set, diferença, sets, troca de lado, precisão dos bots e levantamento automático.

## Gráficos (URP)

O jogo usa o **Universal Render Pipeline** com cor linear, HDR, sombras suaves, oclusão de ambiente (SSAO) e pós-processamento (ACES, bloom, cor de fim de tarde).
Em Configurações → Vídeo há três níveis: **Leve**, **Médio** (padrão, pensado para vídeo integrado) e **Alto**.

- Recriar tudo: menu **Pé na Areia → Configurar gráficos (URP)** e depois **Criar cena de partida 2x2**.
- Céu e mar são shaders próprios (`Assets/Art/Ambiente/Shaders`). O horário (manhã, tarde, fim de tarde, noite) fica no componente **IluminacaoPraia**, no objeto **Sol**.
- Animação dos atletas: clipes CC0 da Universal Animation Library (Quaternius) em `Assets/Art/Animacoes`, num Animator (parado, andar, trote, sprint, pulo, comemoração). Os gestos do futevôlei (pé, coxa, peito, cabeça, shark, saque) continuam procedurais, misturados por cima dos clipes.
- Capturas para comparar o visual: **Pé na Areia → Capturar prévias do visual** (salva em `Docs/capturas/visual`).
