# Débitos técnicos, riscos e oportunidades

Registro iniciado na análise da Fase 0 (05/12/2026). Cada item descreve o problema, o impacto e uma possível abordagem. Qualquer correção precisa respeitar o contrato público descrito em `ARCHITECTURE.md` §5.

**Situação em 05/12/2026:**
- **Resolvidos (versão 2.0.x):** TD-01, TD-02 (parcial), TD-05, TD-06 (parcial), TD-07, TD-08, TD-09, TD-10, TD-13 (parcial), TD-14 e TD-15. Todos compilam e foram **validados manualmente pela demo em 05/12/2026** (checklist em `DEVELOPMENT.md` §4). A versão foi publicada no nuget.org pelo workflow do GitHub.
- **Em aberto:** TD-03, TD-04, TD-11 e TD-12.

Severidade: **Alta** (quebra uso real ou bloqueia trabalho) · **Média** (comportamento incorreto em cenários plausíveis) · **Baixa** (qualidade/manutenção).

## Riscos de ambiente e processo

### TD-01 — Build bloqueado em toolchain atual — **RESOLVIDO em 05/12/2026**
- **Problema (original):** a biblioteca mirava .NET Framework 4.5, e o VS 18 / MSBuild 18 falhava com `MSB3644` (targeting pack 4.5 ausente).
- **Decisão:** o target foi atualizado para **4.8** (`.csproj`, nuspec `lib\net48`, README). O build em Release passa.
- **Impacto para consumidores:** projetos em .NET Framework abaixo de 4.8 não conseguem instalar a próxima versão e ficam na 1.0.4. Isso por si só exigiria um *minor*. A versão final é **2.0.x** por causa do TD-13.

### TD-02 — Versão duplicada e publicação manual (Baixa) — **RESOLVIDO PARCIALMENTE em 05/12/2026**
- **Feito:** CI no Gitea e publicação automatizada no GitHub via Trusted Publishing. A versão `2.0.<run_number>` é aplicada pelo workflow, que confere a `FileVersion` da DLL antes de empacotar (`DEVELOPMENT.md` §5). A base `2.0.0` continua duplicada em `AssemblyInfo.cs` e no nuspec, mas só serve para builds locais.
- **Problema:** versão mantida à mão em `AssemblyInfo.cs` e no nuspec; empacotamento manual a partir de `bin\Release`; sem CI.
- **Impacto:** fácil publicar versão divergente entre DLL e pacote, ou empacotar uma DLL Debug/antiga.
- **Abordagem possível:** checklist de release em `DEVELOPMENT.md` (já existe) ou, futuramente, migrar para `.csproj` SDK-style com `<Version>` único e `dotnet pack`. Só com autorização.

### TD-03 — Metadados do pacote incompletos (Baixa)
- **Problema:** o nuspec não declara licença (`<license>`/`<licenseUrl>`), ícone, `repository` nem README; não inclui XML docs nem símbolos.
- **Impacto:** página do NuGet menos informativa; sem IntelliSense de documentação para consumidores.
- **Abordagem possível:** adicionar `<license type="expression">MIT</license>` e `<repository>` na próxima publicação.

### TD-04 — Sem testes automatizados (Média)
- **Problema:** nenhuma cobertura; validação apenas manual pela demo.
- **Impacto:** regressões em posicionamento/animação/cores só aparecem visualmente.
- **Abordagem possível:** manter checklist manual (`DEVELOPMENT.md` §4). Testes automatizados de UI WinForms têm custo alto; se criados, começar pela lógica de cálculo de posição extraída para um método puro — o que implicaria refatoração (fora desta fase).

## Comportamento e robustez (`source/Vip.Notification/frmAlert.cs`)

### TD-05 — 10º alerta simultâneo fica sem posição (Média) — **RESOLVIDO em 05/12/2026**
- **Decisão e implementação:** fechar o mais antigo. `CloseOldestAlert()` fecha imediatamente o primeiro `frmAlert` de `Application.OpenForms`, e o novo alerta ocupa o slot liberado.
- **Problema:** `ShowAlert` (`frmAlert.cs:71-84`) só posiciona se achar um slot `alert1`…`alert9` livre. Sem slot, o form mantém `Name = "frmAlert"` e `Location` padrão.
- **Impacto:** o 10º+ alerta provavelmente aparece no canto superior esquerdo e vários se sobrepõem (efeito visual não verificado em execução).
- **Abordagem possível:** definir comportamento desejado (descartar, esperar, reaproveitar o mais antigo) — **regra de negócio a confirmar**.

### TD-06 — Somente monitor principal e área de trabalho começando em (0,0) (Média) — **RESOLVIDO PARCIALMENTE em 05/12/2026**
- **Feito:** a posição usa `WorkingArea.Right/Bottom`, então a barra de tarefas em qualquer borda é respeitada. Multimonitor continua fora por decisão.
- **Problema:** o cálculo usa `Screen.PrimaryScreen.WorkingArea.Width/Height`, ignorando `WorkingArea.X/Y` e o monitor da aplicação (`frmAlert.cs:79-86`).
- **Impacto:** com barra de tarefas à esquerda/em cima ou multimonitor, o toast pode ficar deslocado ou em outro monitor.
- **Abordagem possível:** usar `WorkingArea.Right/Bottom`. Isso não muda nada no cenário comum (barra de tarefas embaixo) e corrige os demais.
- **Decisão (05/12/2026):** não implementar suporte a multimonitor por enquanto, só se houver necessidade. O alerta continua no monitor principal.

### TD-07 — Sem marshaling para a thread de UI (Média) — **RESOLVIDO em 05/12/2026**
- **Implementação:** `Alert.Show` despacha via `BeginInvoke` para o primeiro form aberto do aplicativo. Se não houver form do aplicativo, mantém o comportamento antigo. Risco residual registrado em `ARCHITECTURE.md` §6.
- **Problema:** `Alert.ShowXxx` cria o form na thread chamadora; não há `InvokeRequired`.
- **Impacto:** chamadas de `Task`/`Thread`/callbacks de rede geram form sem loop de mensagens (trava ou some) ou exceções de *cross-thread* em cenários mistos.
- **Abordagem possível:** documentar a restrição (feito em `ARCHITECTURE.md` §6) ou, futuramente, despachar para um form aberto via `BeginInvoke`.

### TD-08 — Cast rígido sobre `Application.OpenForms` por nome (Baixa) — **RESOLVIDO em 05/12/2026**
- **Implementação:** o slot é considerado livre com `Application.OpenForms[nome] == null`, sem cast.
- **Problema:** `(frmAlert) Application.OpenForms[formName]` (`frmAlert.cs:74`).
- **Impacto:** `InvalidCastException` se o app hospedeiro tiver outro form chamado `alert1`…`alert9`.
- **Abordagem possível:** usar `as frmAlert` ou nomes com prefixo menos provável (o nome não é contrato público).

### TD-09 — Igualdade exata em `double` na animação (Baixa) — **RESOLVIDO em 05/12/2026** (`>=`/`<=`)
- **Problema:** `Opacity == 1.0` e `Opacity == 0.0` após somas de `0.1` (`frmAlert.cs:46,57`).
- **Impacto:** hoje funciona porque `Form.Opacity` faz *clamp* (com um tick extra); frágil se a lógica mudar.
- **Abordagem possível:** usar `>=`/`<=`.

### TD-10 — Recursos gráficos não liberados explicitamente (Baixa) — **RESOLVIDO em 05/12/2026**
- **Implementação:** em vez de cache, o form descarta os bitmaps que criou: o ícone padrão do designer em `ShowAlert`, e os demais em `OnFormClosed`. A imagem custom do chamador é preservada.
- **Problema:** cada acesso a `Resources.xxx48px` cria um novo `Bitmap`; `PictureBox` não descarta a `Image` no `Dispose`.
- **Impacto:** objetos GDI liberados só pelo GC; irrelevante em uso normal, pode pesar com volume muito alto de alertas.
- **Abordagem possível:** cachear os bitmaps em campos estáticos.

### TD-11 — Duração das animações dependente do timer do sistema (Baixa)
- **Problema:** `Timer.Interval = 1` com `System.Windows.Forms.Timer` (resolução ~15 ms).
- **Impacto:** entrada/saída duram ~0,3 s/~0,2 s em média, variando por máquina; não há como configurar.
- **Abordagem possível:** nenhuma ação necessária a menos que haja requisito.

## API pública

### TD-12 — Superfície pública maior que a necessária (Baixa)
- **Problema:** `AlertAction`, `AlertType`, `frmAlert` e `Properties.Resources` são públicos, embora só `Alert` seja a API pretendida; `Alert` tem construtor público inútil (deixou de ser `static` em `a5e2f94`, motivo desconhecido).
- **Impacto:** reduzir visibilidade quebra compatibilidade binária de quem eventualmente usa esses tipos.
- **Abordagem possível:** só em uma versão *major*, se desejado.

### TD-13 — Grafia `Sucess` (Baixa) — **RESOLVIDO PARCIALMENTE em 05/12/2026 (breaking change)**
- **Decisão:** `ShowSucess` foi renomeado para `ShowSuccess` sem manter o alias, e a versão subiu para **2.0.x**. O README e a demo foram atualizados. `AlertType.Sucess`, `sucess48px` e os controles/textos da demo continuam com a grafia antiga.
- **Impacto para consumidores:** quem atualizar da 1.0.4 precisa trocar `Alert.ShowSucess` por `Alert.ShowSuccess`. Binários compilados contra a 1.0.4 que chamem `ShowSucess` falham com `MissingMethodException` se receberem a DLL 2.0 sem recompilar.
- **Problema:** erro de grafia em `ShowSucess`, `AlertType.Sucess`, `sucess48px`, demo e README.
- **Impacto:** cosmético, mas permanente enquanto o contrato for mantido.
- **Abordagem possível:** adicionar `ShowSuccess` como alias e marcar `ShowSucess` com `[Obsolete]` (não-breaking), se desejado.

### TD-14 — Sem validação de argumentos (Baixa) — **RESOLVIDO em 05/12/2026**
- **Implementação:** `interval <= 0` usa o padrão de 1850 ms, sem lançar exceção. `message` nulo continua aceito e vira texto vazio.
- **Problema:** `message` nulo ou `interval` ≤ 0 não são validados.
- **Impacto:** `interval <= 0` em `Timer.Interval` lança `ArgumentOutOfRangeException` dentro do `Tick` (fora do contexto do chamador). **[Inferido]**
- **Abordagem possível:** validar em `Alert` ou no início de `ShowAlert`.

## Correções vindas de projetos consumidores

### TD-15 — Toast é ativado ao aparecer ou ao ser clicado (Alta) — *proposta de um projeto consumidor (PDV)* — **APLICADO em 05/12/2026**, como descrito abaixo
- **Problema:** `TopMost = true` (`frmAlert.Designer.cs:98`) faz o WinForms ativar a janela ao exibi-la, mesmo com `ShowWithoutActivation => true` (`frmAlert.cs:16`). Clicar no toast também o ativa. **[Relatado pelo projeto consumidor. A correção abaixo foi validada em execução em 05/12/2026]**
- **Impacto:**
  - O campo focado no aplicativo perde o foco quando o toast aparece ou é clicado.
  - Enquanto o toast está ativo, ele vira o dono de janelas abertas sem dono explícito (`MessageBox.Show(texto)`, `ShowDialog()` sem owner). Essas janelas **fecham junto** quando o toast some pelo tempo.
- **Correção (aplicada):**
  1. `frmAlert.Designer.cs`: remover `this.TopMost = true;`. O equivalente no designer é `TopMost = False`.
  2. `frmAlert.cs`, `#region Properties`, logo abaixo de `ShowWithoutActivation`:
     ```csharp
     private const int WS_EX_TOPMOST = 0x00000008;
     private const int WS_EX_NOACTIVATE = 0x08000000;
     private const int WM_MOUSEACTIVATE = 0x0021;
     private const int MA_NOACTIVATE = 3;

     // TopMost activates the window even with ShowWithoutActivation. While active, the alert becomes the owner
     // of ownerless windows (MessageBox, ShowDialog), which then close together when the alert times out.
     protected override CreateParams CreateParams
     {
         get
         {
             var createParams = base.CreateParams;
             createParams.ExStyle |= WS_EX_TOPMOST | WS_EX_NOACTIVATE;
             return createParams;
         }
     }
     ```
  3. `frmAlert.cs`, `#region Events`, antes de `CloseAlert_Click`:
     ```csharp
     protected override void WndProc(ref Message m)
     {
         // The click is still delivered (and closes the alert), but does not activate the window.
         if (m.Msg == WM_MOUSEACTIVATE)
         {
             m.Result = (IntPtr) MA_NOACTIVATE;
             return;
         }

         base.WndProc(ref m);
     }
     ```
- **Ajuste em relação à proposta original:** a variável `parametros` e os comentários em português foram trocados por `createParams` e comentários em inglês, para seguir `CONVENTIONS.md` §2. As constantes Win32 em `MAIÚSCULAS` são uma exceção aceitável, porque são nomes da API do Windows. A lógica é idêntica.
- **Compatibilidade:** não quebra quem já usa. As assinaturas públicas não mudam, e os novos membros são `protected override`. A única diferença observável é que `frmAlert.TopMost` passa a retornar `false`, embora a janela continue sempre na frente.
- **Verificação manual antes de publicar** (somar ao checklist de `DEVELOPMENT.md` §4):
  1. O toast aparece no canto inferior direito, com animação de entrada e saída, na frente das outras janelas.
  2. Clicar no texto, no ícone ou no X fecha o alerta.
  3. Toasts seguidos continuam empilhados (`alert1`, `alert2`…).
  4. Com um campo de texto focado na demo ou no aplicativo consumidor, o cursor continua no campo quando o toast aparece **e** quando é clicado.
  5. Um `MessageBox.Show(...)` aberto enquanto o toast está visível **não** fecha quando o toast some.
- **Commit sugerido pelo projeto de origem:** "Impede que o alerta seja ativado ao aparecer ou ao ser clicado". Pela convenção do repositório (`CONVENTIONS.md` §5), em inglês: "Prevent alert from being activated when shown or clicked".

## Itens menores

- `source/nuget.config` aponta para `..\packages`, mas não há pacotes.
- `frmDemo.cs:29` tem linha em branco com espaços (vinda do commit `a5e2f94`).
