---
name: pe-na-areia-testes
description: Compila o projeto Unity Pé na Areia e roda os testes EditMode no Windows, explicando o resultado em português simples. Use quando pedirem para testar, compilar ou ver se algo quebrou.
---

# Rodar os testes do Pé na Areia

1. Descubra a pasta do projeto (a que tem `ProjectSettings/ProjectVersion.txt`).
2. Veja se o Unity está aberto nesse mesmo projeto (`Get-Process Unity`). Se estiver, **não feche sem perguntar**: avise o dono e
   proponha rodar numa cópia separada (`git worktree add ..\PeNaAreia-testes <branch>`).
3. Rode:

   ```powershell
   & "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -nographics `
     -projectPath "<pasta>" -runTests -testPlatform EditMode `
     -testResults "<pasta>\Logs\testes.xml" -logFile "<pasta>\Logs\testes.log"
   ```

   Na primeira vez numa pasta nova ele importa tudo e pode levar alguns minutos.
4. Leia `Logs/testes.xml`: total, passou, falhou. Se o XML não existir, procure `error CS` em `Logs/testes.log`:
   é erro de compilação.
5. Responda curto: "X de Y testes passaram". Para cada falha: nome do teste, a mensagem e o arquivo provável.
   Não mude código só para fazer teste passar sem dizer o que mudou e por quê.
