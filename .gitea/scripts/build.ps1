# Compila a solution do Vip.Notification (lib + demo) em Release e gera o .nupkg a partir do nuspec,
# apenas para validar o build e o empacotamento. Nada é publicado e a versão do AssemblyInfo NÃO é alterada
# (a versão real só é aplicada na publicação, no workflow do GitHub).
param(
    [Parameter(Mandatory)][string] $PackageDir
)

[Console]::OutputEncoding = [Text.Encoding]::UTF8
$ErrorActionPreference = 'Stop'

$msbuild = 'C:\BuildTools\MSBuild\Current\Bin\amd64\MSBuild.exe'
$nuget = 'C:\BuildTools\NuGet\nuget.exe'
foreach ($caminho in $msbuild, $nuget) {
    if (-not (Test-Path -LiteralPath $caminho)) { throw "Ferramenta não encontrada no runner: $caminho" }
}

$raiz = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path

# O workspace do runner (LocalSystem) fica em C:\Windows\System32\config\systemprofile\... Com AnyCPU (a Demo é WinExe com .resx),
# o GenerateResource roda num task host de 32 bits, que é redirecionado para SysWOW64 e não acha os arquivos.
# Mesma solução do VipERP e do Vip.Update: compilar a partir de um drive mapeado com subst.
# Drives reservados: U: (Vip.Update), V: (VipERP), N: (Vip.Notification).
$drive = 'N:'
$exitCode = $null
try {
    & subst.exe $drive /D 2>$null | Out-Null
    & subst.exe $drive $raiz
    if ($LASTEXITCODE -ne 0) { throw "Falha ao mapear $raiz em $drive" }

    # Sem pacotes NuGet na solution: não há nuget restore.
    & $msbuild "$drive\source\Vip.Notification.sln" /nologo /nr:false /m /v:minimal /p:Configuration=Release "/p:Platform=Any CPU"
    $exitCode = $LASTEXITCODE
} finally {
    & subst.exe $drive /D 2>$null | Out-Null
}
if ($exitCode -ne 0) { throw "MSBuild falhou (código $exitCode)" }

# O nuspec referencia ..\source\Vip.Notification\bin\Release\Vip.Notification.dll, relativo à pasta nuget\.
if (Test-Path -LiteralPath $PackageDir) { Remove-Item -LiteralPath $PackageDir -Recurse -Force }
New-Item -ItemType Directory -Path $PackageDir | Out-Null
& $nuget pack (Join-Path $raiz 'nuget\Vip.Notification.nuspec') -OutputDirectory $PackageDir -NonInteractive
if ($LASTEXITCODE -ne 0) { throw "nuget pack falhou (código $LASTEXITCODE)" }

Get-ChildItem -LiteralPath $PackageDir | Format-Table Name, Length
Write-Host "Pacote pronto em $PackageDir"
