# Convenções de código identificadas

Levantadas a partir de todos os arquivos `.cs` escritos à mão (`Alert.cs`, `frmAlert.cs`, `AlertType.cs`, `AlertAction.cs`, `frmDemo.cs`, `Program.cs`). O código é pequeno, então "predominante" aqui significa "presente na maioria desses arquivos". Siga estas convenções em código novo, mesmo que não sejam as que você usaria em um projeto novo.

## 1. Organização

- **Um tipo por arquivo**; nome do arquivo = nome do tipo. Namespace = nome do projeto (`Vip.Notification`, `Vip.Notification.Demo`), com bloco `namespace { }` (sem *file-scoped namespace*).
- Arquivos na raiz do projeto (sem subpastas por camada). Recursos em `Resources/`, metadados em `Properties/`.
- Forms seguem o par padrão do WinForms: `frmX.cs` (lógica) + `frmX.Designer.cs` (gerado) + `frmX.resx`. **Não edite `*.Designer.cs` à mão** além do que o designer faria; prefira alterar pelo designer ou manter a mesma forma do código gerado.
- **`#region`** agrupa membros em todas as classes escritas à mão:
  - Forms: `Properties` (campos e propriedades), `Constructor`, `Events`, `Methods`.
  - `Alert`: `Properties`, uma região por tipo de alerta (`Success`, `Information`, `Warning`, `Error`, `Custom`) e `Methods`.
- Sobrecargas curtas delegam para a mais completa (`ShowSuccess(msg)` → `ShowSuccess(msg, IntervalDefault)`), e todas terminam no `private static Show(...)`.

## 2. Nomenclatura

| Elemento | Convenção | Exemplos |
|---|---|---|
| Forms | prefixo minúsculo `frm` + PascalCase | `frmAlert`, `frmDemo` |
| Controles | prefixo húngaro de 3–4 letras | `ptbLogo`/`ptbClose` (PictureBox), `lblMessage`, `btnSucess`, `linkProject` |
| Handlers de evento | `controle_Evento` (padrão do designer); handler compartilhado em PascalCase descritivo | `timer_Tick`, `btnError_Click`, `CloseAlert_Click` |
| Campos privados | `_camelCase` predominante | `_action`, `_interval` |
| Exceções à regra acima | `camelCase` sem `_` | `positionX`, `positionY` (em `frmAlert`) |
| Constantes/estáticos privados | PascalCase, `private static readonly` | `IntervalDefault` |
| Métodos públicos | `ShowXxx` em PascalCase | `ShowWarning` |
| Enums | PascalCase, singular | `AlertType`, `AlertAction` |
| Recursos | `nome48px` minúsculo | `information48px` |

- Identificadores e comentários em **inglês**. Textos da demo em português; README em inglês.
- A grafia `Sucess` é histórica. O método público foi corrigido para `ShowSuccess` na 2.0, mas `AlertType.Sucess`, o recurso `sucess48px` e os controles da demo (`btnSucess`) mantêm a grafia antiga. Não renomeie membros públicos sem decisão explícita (veja `ARCHITECTURE.md` §5).

## 3. Estilo

- Indentação de 4 espaços, chaves em linha própria (estilo Allman).
- `var` para variáveis locais quando o tipo é evidente (`var frm = new frmAlert();`).
- `if` de uma linha sem chaves quando curto (`if (Opacity == 0.0) Close();`).
- Recursos de C# até ~7.3: propriedade *expression-bodied* (`ShowWithoutActivation => true`), literal `default` em parâmetro opcional. Não há `LangVersion` nos `.csproj`, logo vale o padrão do compilador para .NET Framework (C# 7.3). Não use recursos mais novos sem confirmar.
- Membros de implementação ficam `internal` (`frmAlert.ShowAlert`); a API pública é exposta só por `Alert`.

## 4. Práticas ausentes (não introduzir sem decisão)

- Sem injeção de dependência, interfaces, logging, tratamento de exceções, validação de argumentos, `async`, configuração externa, pacotes NuGet de terceiros nem testes automatizados.
- Sem comentários XML (`///`) na API pública.

Essas ausências são o estado real do projeto. Se uma mudança realmente precisar de alguma delas, trate como decisão explícita (registre em `TECHNICAL_DEBT.md` ou pergunte), não como padrão implícito.

## 5. Commits

Mensagens curtas em inglês, no imperativo (`Add interval as optional parameter`, `Change target framework and update readme.md`). A versão sobe junto com a mudança no mesmo commit (veja `DEVELOPMENT.md` §5).
