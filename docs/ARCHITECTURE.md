# Arquitetura — Vip.Notification

> Legenda usada neste documento:
> **[Comprovado]** lido no código · **[Inferido]** deduzido de evidências, não executado · **[A confirmar]** depende de resposta humana.

## 1. Visão geral

`Vip.Notification` é uma **biblioteca de classe .NET Framework (WinForms)** que exibe notificações do tipo *toast* no canto inferior direito da tela. É distribuída como pacote NuGet `Vip.Notification` (versão atual 1.0.4). **[Comprovado]**

Não há banco de dados, rede, configuração externa, logging, injeção de dependência nem integrações externas. Toda a biblioteca consiste em uma fachada estática, um formulário e dois enums. **[Comprovado]**

## 2. Estrutura do repositório

```
Vip.Notification/
├── README.md                 # Página pública (GitHub/NuGet), em inglês
├── LICENSE                   # MIT
├── CLAUDE.md                 # Guia para agentes (Claude Code)
├── docs/                     # Documentação técnica (este diretório)
├── assets/                   # GIF/PNG de demonstração usados no README
├── .gitea/                   # CI no Gitea (origem): workflows/ci.yml + scripts/build.ps1
├── .github/workflows/        # nuget.yml: publicação no nuget.org (mirror GitHub, Trusted Publishing)
├── nuget/
│   └── Vip.Notification.nuspec   # Manifesto do pacote NuGet (*.nupkg gerados são ignorados pelo git)
└── source/
    ├── Vip.Notification.sln      # Solution VS 2019 (formato 12.00, VS 16)
    ├── nuget.config              # repositoryPath = ..\packages (nenhum pacote é usado hoje)
    ├── Vip.Notification/         # Biblioteca (o produto)
    │   ├── Alert.cs              # Fachada pública estática
    │   ├── AlertType.cs          # Enum público dos tipos de alerta
    │   ├── AlertAction.cs        # Enum público da máquina de estados da animação
    │   ├── frmAlert.cs           # Form do toast: posicionamento, cores, animação
    │   ├── frmAlert.Designer.cs  # Gerado pelo designer do WinForms
    │   ├── frmAlert.resx
    │   ├── Properties/           # AssemblyInfo (versão) + Resources (ícones embutidos)
    │   └── Resources/*.png       # Ícones 48px: close, error, information, sucess, warning
    └── Vip.Notification.Demo/    # App WinForms de demonstração (não é publicado)
        ├── Program.cs            # Main → Application.Run(new frmDemo())
        └── frmDemo.cs            # 5 botões, um por tipo de alerta
```

| Projeto | Tipo | Framework | Papel |
|---|---|---|---|
| `Vip.Notification` | Library (`.dll`) | .NET Framework **4.8** (era 4.5 até a 1.0.4) | Produto publicado no NuGet |
| `Vip.Notification.Demo` | WinExe | .NET Framework **4.8** | Demonstração manual; referencia a lib via `ProjectReference` |

Ambos usam o formato **antigo de `.csproj` (não SDK-style)**, `ToolsVersion="15.0"`, sem `PackageReference`. **[Comprovado]**

## 3. Componentes

### 3.1 `Alert` (fachada pública) — `source/Vip.Notification/Alert.cs`

- Classe `public` **não estática** (era `static` até o commit `a5e2f94`), contendo apenas métodos estáticos. **[Comprovado]**
- Para cada tipo há duas sobrecargas: `(message)` e `(message, interval)`. O intervalo padrão é `IntervalDefault = 1850` ms. **[Comprovado]**
- `ShowCustom(message, Image image = null, Color color = default)` e `ShowCustom(message, int interval, Image image = null, Color color = default)`. Quando `color == default`, usa `Color.FromArgb(83, 92, 104)`; quando `image == null`, `frmAlert` usa o ícone de informação. **[Comprovado]**
- Todos os `ShowXxx` delegam para o `private static Show(...)`. Ele:
  - troca `interval <= 0` pelo padrão de 1850 ms;
  - quando chamado fora da thread de UI, procura em `Application.OpenForms` o primeiro form do aplicativo (que não seja `frmAlert`, com handle criado e não descartado) e se reexecuta nele via `BeginInvoke`;
  - caso contrário, cria uma **nova instância** de `frmAlert` e chama `ShowAlert(...)`.

  Não há fila, singleton nem estado compartilhado além de `Application.OpenForms`. **[Comprovado]**

### 3.2 `frmAlert` (toast) — `source/Vip.Notification/frmAlert.cs`

Propriedades do form (designer): sem borda, `ShowInTaskbar = false`, `DoubleBuffered = true`, `AutoScaleMode = None`, `ClientSize = 400x81`, fonte Segoe UI. **[Comprovado]**

**Não ativação (TD-15):** o toast fica sempre na frente e nunca é ativado.
- **Ao aparecer:** `ShowWithoutActivation => true`, somado a `CreateParams`, que acrescenta `WS_EX_TOPMOST | WS_EX_NOACTIVATE`.
- **Ao ser clicado:** `WndProc` responde `WM_MOUSEACTIVATE` com `MA_NOACTIVATE`. O clique continua chegando aos handlers.
- **Por que não `TopMost = true`:** a propriedade ativa a janela mesmo com `ShowWithoutActivation`. Ativo, o toast virava dono de `MessageBox`/`ShowDialog` sem owner, que fechavam junto com ele.
- **Efeito colateral:** a propriedade `frmAlert.TopMost` retorna `false`, embora a janela seja *topmost*. **[Comprovado no código e validado em execução em 05/12/2026]**

**Imagens:** em `OnFormClosed`, o form descarta os bitmaps que criou a partir de `Properties.Resources`. A imagem passada pelo chamador em `ShowCustom` **não** é descartada. **[Comprovado]**

Controles: `ptbLogo` (ícone), `lblMessage` (texto branco, Segoe UI 10), `ptbClose` (ícone fechar), `timer` (`System.Windows.Forms.Timer`). **Qualquer clique** no form, no ícone, no texto ou no botão fechar dispara `CloseAlert_Click`, que inicia o fechamento. **[Comprovado]**

Cores por tipo (em `ShowAlert`): **[Comprovado]**

| `AlertType` | Ícone | `BackColor` |
|---|---|---|
| `Sucess` | `sucess48px` | `Color.SeaGreen` |
| `Information` | `information48px` | `Color.RoyalBlue` |
| `Warning` | `warning48px` | `FromArgb(230, 126, 34)` |
| `Error` | `error48px` | `FromArgb(231, 76, 60)` |
| `Custom` | `image ?? information48px` | cor recebida |

### 3.3 Enums

- `AlertType { Sucess, Information, Warning, Error, Custom }` — público, mas não aparece em nenhuma assinatura pública; é usado internamente. **[Comprovado]**
- `AlertAction { Start, Wait, Close }` — público, mas é estado interno da animação. **[Comprovado]**

## 4. Fluxo de execução

```
Alert.ShowXxx(message[, interval])
  └─ Alert.Show(...)          interval <= 0 → 1850; fora da thread de UI → BeginInvoke num form do app
       └─ new frmAlert().ShowAlert(message, type, interval[, image, color])
            1. Opacity = 0; StartPosition = Manual
            2. SetPosition(): 1º slot livre "alert1".."alert9" (Application.OpenForms[nome] == null)
               → Name = "alertN"; posição inicial X = WorkingArea.Right - Width + 15
                                    Y = WorkingArea.Bottom - Height*N - 5*N
               Sem slot livre → CloseOldestAlert() fecha o frmAlert mais antigo e SetPosition() de novo
            3. Posição final X = WorkingArea.Right - Width - 5   (desliza 20 px para a esquerda)
            4. Descarta o ícone padrão do designer; aplica ícone/cor do tipo, texto, intervalo
            5. _action = Start; timer.Interval = 1; timer.Start(); Show()   (não modal, sem ativar)
```

### 4.1 Máquina de estados da animação (`timer_Tick`) **[Comprovado]**

| Estado | A cada tick | Transição |
|---|---|---|
| `Start` | `Interval = 1`; `Opacity += 0.1`; `Left--` enquanto não chega à posição final | quando chegou à posição **e** `Opacity >= 1.0` → `Wait` |
| `Wait` | `Interval = _interval` | → `Close` (o próximo tick ocorre após `_interval` ms) |
| `Close` | `Interval = 1`; `Opacity -= 0.1`; `Left -= 3` | quando `Opacity <= 0.0` → `Close()` do form |

- O clique em qualquer área força `_action = Close` com `Interval = 1`, mesmo durante `Start`. **[Comprovado]**
- O `Timer` do WinForms tem resolução prática de ~15 ms, então `Interval = 1` não significa 1 ms; a duração das animações depende do sistema. **[Inferido]**
- Como o form é exibido com `Show()` (não modal), `Close()` também o descarta (`Dispose`), liberando o `timer` via `components`. **[Inferido — comportamento padrão do WinForms]**

### 4.2 Empilhamento

- Até **9** toasts simultâneos, identificados pelo `Name` (`alert1` = mais baixo). Um slot liberado é reutilizado pelo próximo alerta. **[Comprovado]**
- Com os 9 slots ocupados, o próximo alerta fecha **imediatamente, sem animação**, o `frmAlert` mais antigo e ocupa o slot dele. "Mais antigo" é o primeiro `frmAlert` em `Application.OpenForms`, que mantém a ordem de abertura. **[Comprovado no código e validado em execução em 05/12/2026]**
- A posição usa `Screen.PrimaryScreen.WorkingArea.Right/Bottom`, então respeita a barra de tarefas em qualquer borda. Fica **sempre no monitor principal**; multimonitor não será implementado por enquanto (decisão de 05/12/2026). **[Comprovado]**
- Um form do aplicativo chamado `alert1`…`alert9` apenas ocupa aquele slot; não há mais cast. **[Comprovado]**

## 5. Contrato público (preservar)

Tudo abaixo é `public` no assembly publicado e, portanto, faz parte do contrato binário/fonte com os consumidores do NuGet:

| Tipo | Membros públicos |
|---|---|
| `Vip.Notification.Alert` | `ShowSuccess` (era `ShowSucess` até a 1.0.4), `ShowInformation`, `ShowWarning`, `ShowError` (2 sobrecargas cada), `ShowCustom` (2 sobrecargas com parâmetros opcionais), construtor implícito |
| `Vip.Notification.AlertType` | `Sucess`, `Information`, `Warning`, `Error`, `Custom` |
| `Vip.Notification.AlertAction` | `Start`, `Wait`, `Close` |
| `Vip.Notification.frmAlert` | classe `Form` pública com construtor público (`ShowAlert` é `internal`; `CreateParams`, `WndProc` e `OnFormClosed` são `protected override`) |
| `Vip.Notification.Properties.Resources` | classe pública (gerada por `PublicResXFileCodeGenerator`) com os `Bitmap` `close48px`, `error48px`, `information48px`, `sucess48px`, `warning48px` |

Pontos sensíveis:

- Na 2.0, `ShowSucess` foi renomeado para **`ShowSuccess`**, sem manter o nome antigo. Essa foi uma *breaking change* aceita, e é o motivo do *major* 2. A grafia `Sucess` ainda existe em `AlertType.Sucess` e em `Properties.Resources.sucess48px`. Corrigi-las também quebraria compatibilidade.
- Parâmetros opcionais (`image`, `color`) são compilados no **chamador**; mudar seus valores padrão não afeta binários já compilados.
- Valores padrão observáveis pelos usuários: intervalo 1850 ms, cores por tipo, posição no canto inferior direito, fechamento por clique, não roubar foco (nem ao aparecer, nem ao ser clicado).

## 6. Restrições de uso

- **Chamadas fora da thread de UI:** são despachadas via `BeginInvoke`, sem bloquear, para o primeiro form aberto do aplicativo. Se não houver nenhum form do aplicativo aberto, o toast é criado na própria thread chamadora, como nas versões ≤ 1.0.4, e não funciona corretamente sem loop de mensagens. **[Comprovado]**
- **Risco residual:** `Application.OpenForms` é lido a partir da thread chamadora. Abrir ou fechar forms na thread de UI ao mesmo tempo pode, em tese, gerar `InvalidOperationException` na enumeração. **[Inferido; não observado]**
- **Exceções:** não há tratamento de exceções nem logging na biblioteca; as exceções propagam para o chamador. **[Comprovado]**

## 7. Testes

Não existe projeto de testes automatizados. O CI do Gitea garante apenas que o projeto compila e que o pacote é gerado. O comportamento é validado manualmente via `Vip.Notification.Demo` (checklist em `DEVELOPMENT.md` §4). **[Comprovado]**
