# Agentes de IA no Pé na Areia (OpenBot + Codex)

Guia simples para usar o **OpenBot** e o **Codex** ajudando no jogo.

## O que é cada coisa

- **OpenBot** (o ícone roxo com dois círculos): um app que cria "funcionários de IA". Ele não tem inteligência própria:
  cada agente usa um "motor" que você já tem, como o **Claude** ou o **Codex**. Cada agente tem um nome, instruções e uma
  pasta própria em `C:\Users\<você>\OpenBot\Agents\`. Uso pessoal é grátis.
- **Codex**: o agente de programação da OpenAI, que vem com o seu plano do ChatGPT. Ele lê o arquivo `AGENTS.md`
  da raiz do repositório e segue as regras do projeto sozinho.
- **AGENTS.md** e **`.agents/skills/`**: as regras e "receitas" do projeto. Servem para o Codex, para o OpenBot e para o Claude.

## Como está o seu PC hoje (visto em 10/12/2026)

- OpenBot 0.81.3 instalado, motor preferido: **Claude**. Também tem o OpenCode. Ainda **nenhum agente criado**.
- O app do Codex está instalado e logado, mas o OpenBot ainda **não usa o Codex** como motor
  (ele precisa do comando `codex` funcionando no PowerShell, e hoje esse comando não existe no PC).

## Passo 1: ligar o Codex no OpenBot (opcional)

1. Instale o Codex de linha de comando seguindo a página oficial: https://developers.openai.com/codex
   (o jeito comum é `npm install -g @openai/codex`, que precisa do Node.js instalado).
2. Abra o PowerShell e digite `codex`. Na primeira vez ele pede para entrar com a sua conta do ChatGPT. Entre.
3. Feche e abra o OpenBot de novo. O Codex aparece como motor ao criar um agente.

Se não quiser mexer nisso agora, tudo abaixo funciona com o Claude, que já está ligado.

## Passo 2: uma cópia só para os agentes (importante)

No OpenBot os agentes têm **acesso total** ao PC: mexem em arquivos e rodam comandos sem pedir licença.
Por isso não aponte agentes para a pasta principal `Documents\PeNaAreia`. Faça uma cópia separada:

```powershell
cd $HOME\Documents
git clone https://github.com/rafatheninj4/p-na-areia.git PeNaAreia-agentes
```

Assim, se um agente fizer besteira, você apaga essa pasta e clona de novo. Seu projeto principal fica intacto.

## Passo 3: criar os agentes no OpenBot

No OpenBot, crie um agente novo e cole a descrição abaixo. Ele monta as instruções; confira e salve.

### Agente "Testador"

> Você é o Testador do jogo Pé na Areia (Unity 6). Trabalhe só na pasta `C:\Users\Pichau\Documents\PeNaAreia-agentes`.
> Antes de tudo leia o `AGENTS.md` de lá. Quando eu pedir para testar uma branch: `git fetch`, troque para a branch,
> e siga a skill `.agents/skills/pe-na-areia-testes/SKILL.md`. Responda em português simples:
> quantos testes passaram e, se algo falhou, o que e onde. Não faça commit, push nem merge.

### Agente "Revisor de PR"

> Você revisa Pull Requests do jogo Pé na Areia. Trabalhe só na pasta `C:\Users\Pichau\Documents\PeNaAreia-agentes`.
> Siga o `AGENTS.md` e a skill `.agents/skills/pe-na-areia-revisar-pr/SKILL.md`. Quando eu disser o número ou o nome da
> branch, faça a revisão e me devolva o resumo. Nunca aprove, faça merge ou comente no GitHub sem eu mandar.

### Agente "Ideias e tarefas" (sem acesso ao código)

> Você ajuda a planejar o jogo de futevôlei Pé na Areia. Quando eu contar uma ideia, transforme em uma tarefa curta:
> o que é, por que ajuda o jogo, e como saber que ficou pronto. Guarde a lista em `tarefas.md` na sua pasta.
> Não mexa em nenhuma outra pasta.

## Passo 4: usar o Codex direto no repositório

No app do Codex, abra a pasta `Documents\PeNaAreia-agentes` (ou a principal, se o Unity estiver fechado) e peça,
por exemplo: "rode os testes", "revise a branch X" ou "faça a tarefa Y numa branch nova e abra um PR".
Ele lê o `AGENTS.md` sozinho.

## Regras de segurança

- Nunca cole senha, token ou chave em arquivos do projeto nem nas instruções de um agente.
- Deixe o merge dos PRs sempre com você.
- O OpenBot cobra créditos só para gerar imagem e vídeo; o resto usa os seus planos (Claude e ChatGPT).
