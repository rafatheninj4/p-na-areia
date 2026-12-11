---
name: pe-na-areia-revisar-pr
description: Revisa um Pull Request do Pé na Areia (Unity) com as regras do AGENTS.md e devolve um resumo em português simples. Use quando pedirem para revisar, olhar ou aprovar um PR.
---

# Revisar um PR do Pé na Areia

1. Leia o `AGENTS.md` da raiz.
2. Pegue a diferença do PR (`git fetch origin <branch>` e `git diff origin/main...FETCH_HEAD`).
3. Confira, nesta ordem:
   - **Quebra o jogo?** Erros de lógica, `null` sem checar, física com divisão por zero, regras de pontuação erradas.
   - **`Core` continua puro?** Nada de `MonoBehaviour`, `GameObject` ou `Find` dentro de `Assets/Scripts/Core`.
   - **Testes:** mudança em `Core` sem teste novo ou ajustado é um aviso.
   - **Arquivos:** script novo sem `.meta`, `.meta` apagado de arquivo que existe, cena `.unity` editada na mão
     em vez do gerador, ou coisas de `Library/`/`Temp/` no commit.
   - **Segredos:** qualquer coisa parecida com senha, token ou chave é um problema grave.
   - Textos do jogo e do PR em português.
4. Se puder, rode a skill `pe-na-areia-testes` na branch do PR.
5. Responda em até 10 linhas: veredito (pode juntar / precisa ajuste), os problemas por gravidade com `arquivo:linha`,
   e o que o dono deve testar no Play. **Não aprove nem faça merge sozinho**: quem decide é o dono.
