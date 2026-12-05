# Desenvolvimento, build e publicação

> **[Comprovado]** lido no código/executado · **[Inferido]** deduzido · **[A confirmar]** depende de resposta humana.

## 1. Pré-requisitos

- Windows (WinForms / .NET Framework).
- Visual Studio ou MSBuild com suporte a projetos .NET Framework (a solution foi criada no VS 2019 / v16). **[Comprovado]**
- **Pacote de referência (targeting pack) do .NET Framework 4.8**, usado pela biblioteca e pela demo. **[Comprovado]**
- `nuget.exe` para empacotar localmente (`nuget pack`). No CI e na publicação, ele é fornecido pelo runner. **[Comprovado]**

> Até a versão 1.0.4 a biblioteca mirava o .NET Framework 4.5. Em 05/12/2026 ela passou para **4.8**, porque o targeting pack do 4.5 não está disponível no VS 18 (o erro era `MSB3644`). O build em Release com VS 18 / MSBuild 18 foi executado e passou sem erros. **[Comprovado]**

## 2. Build

### 2.1 Build padrão

```bash
# Git Bash
"/c/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/MSBuild.exe" \
  source/Vip.Notification.sln -p:Configuration=Release -v:minimal -nologo
```

Saídas:

- `source/Vip.Notification/bin/<Config>/Vip.Notification.dll`
- `source/Vip.Notification.Demo/bin/<Config>/Vip.Notification.Demo.exe`

`bin/`, `obj/`, `.vs/`, `packages/` e `*.nupkg` são ignorados pelo `.gitignore`. **[Comprovado]**

## 3. Executar a demo

Abra `source/Vip.Notification.sln`, defina `Vip.Notification.Demo` como projeto de inicialização e execute (F5), ou rode o `.exe` gerado. A janela tem um botão por tipo de alerta (`Sucess`, `Information`, `Warning`, `Error`, `Custom`). **[Comprovado]**

## 4. Testes

Não há testes automatizados. O CI do Gitea (§5) só garante que o código compila e que o pacote é gerado. O comportamento visual precisa ser verificado **manualmente pela demo**. Ao alterar a biblioteca, verifique no mínimo:

1. Os 5 tipos aparecem com ícone e cor corretos.
2. Animação de entrada (fade-in + deslize) e saída (fade-out + deslize).
3. Clicar no texto, no ícone ou no X fecha o alerta imediatamente.
4. Vários toasts seguidos se empilham de baixo para cima, sem sobreposição. Com 9 na tela, o 10º fecha o mais antigo e ocupa o lugar dele.
5. O toast fica na frente das outras janelas e **não rouba o foco**. Com um campo de texto focado, o cursor continua nele quando o toast aparece e quando é clicado.
6. Um `MessageBox.Show(...)` aberto enquanto o toast está visível **não** fecha quando o toast some.
7. Intervalo customizado (`ShowXxx(msg, 5000)`) é respeitado, e intervalo `<= 0` usa o padrão de 1850 ms.
8. `Alert.ShowXxx` chamado de uma thread de segundo plano (por exemplo, `Task.Run`) com um form do aplicativo aberto mostra o toast normalmente.

## 5. CI, versionamento e publicação no NuGet

Em 05/12/2026 os dois fluxos rodaram com sucesso: o CI no Gitea e a publicação no nuget.org pelo mirror do GitHub. **[Comprovado]**

Segue o padrão dos outros projetos da empresa: o **Gitea** é a origem e roda o CI, e o **GitHub** (mirror `leandrovip/Vip.Notification`) publica no nuget.org via *Trusted Publishing*. O nuget.org não aceita Gitea como origem confiável, e o Gitea ignora `.github/workflows`.

### 5.1 CI — `.gitea/workflows/ci.yml`

- **Quando roda:** a cada push em `master`, exceto se o push mudar só `docs/`, `*.md`, `.claude/` ou `assets/`. Também pode ser disparado à mão.
- **Onde roda:** runner `vip-windows`, executando `.gitea/scripts/build.ps1`.
- **O que faz:** compila a solution em Release com o MSBuild de `C:\BuildTools` e roda `nuget pack` só para validar o nuspec. **Nada é publicado.**
- **Drive `N:`:** o build roda a partir do drive `N:`, mapeado com `subst`. Sem isso, a compilação dos `.resx` da demo falha no runner, que roda como LocalSystem. É o mesmo problema e a mesma solução do Vip.Update (que usa `U:`) e do VipERP (que usa `V:`).

### 5.2 Publicação — `.github/workflows/nuget.yml`

- **Disparo:** manual (`workflow_dispatch`) em Actions, no GitHub. O campo opcional `typeBuild` aceita `-beta`.
- **Passos:** roda no `windows-latest` e faz, nesta ordem:
  1. Aplica a versão no `AssemblyInfo.cs`, só dentro do runner.
  2. Compila com MSBuild.
  3. Confere se a `FileVersion` da DLL bate com a versão do build.
  4. Gera o pacote com `nuget pack`.
  5. Faz login no nuget.org com `NuGet/login@v1` (OIDC, sem API key).
  6. Publica com `dotnet nuget push --skip-duplicate`.
- **Pré-requisitos, já configurados:** política de Trusted Publishing no nuget.org (Owner `leandrovip`, Repository `Vip.Notification`, Workflow File `nuget.yml`) e o secret `NUGET_USER` no GitHub.

### 5.3 Versão

- **Formato:** **`2.0.<run_number>`**, em que `run_number` é o contador de execuções do workflow no GitHub, mais o sufixo opcional (`-beta`).
- **Por que 2.0:** a passagem para 4.8 já exigiria um *minor*, e a troca de `ShowSucess` por `ShowSuccess` quebra compatibilidade, o que leva ao *major*.
- **Não edite a versão para publicar.** `AssemblyInfo.cs` (`2.0.0.0`) e o `<version>` do nuspec (`2.0.0`) são só a base de builds locais. O workflow os sobrescreve no runner, e nada é commitado.
- **Mudar o *minor* ou o *major*:** altere o prefixo `2.0.` em `.github/workflows/nuget.yml` e a base nos dois arquivos.
- **Histórico:** até a 1.0.4 a versão era ajustada à mão e o pacote era publicado manualmente com API key.

### 5.4 Conteúdo do pacote

Apenas `lib\net48\Vip.Notification.dll` (até a 1.0.4 era `lib\net45`). Não vão XML de documentação, PDB nem dependências.

## 6. Ambiente

- Não há variáveis de ambiente, `app.config` na biblioteca, nem segredos. O `App.config` da demo só declara o runtime 4.8. **[Comprovado]**
- `source/nuget.config` define `repositoryPath = ..\packages`, mas nenhum projeto usa pacotes NuGet. **[Comprovado]**
