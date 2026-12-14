$ErrorActionPreference = 'Stop'
try {
    Add-Type -Path (Join-Path $PSScriptRoot 'Gravador77.cs') -ReferencedAssemblies @('System.dll','System.Core.dll','System.Windows.Forms.dll','System.Drawing.dll')
    [Gravador77.Program]::Main($PSScriptRoot)
} catch {
    $mensagem = $_ | Out-String
    $mensagem | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'Gravador77_erro.txt') -Encoding UTF8
    Add-Type -AssemblyName System.Windows.Forms
    [System.Windows.Forms.MessageBox]::Show($mensagem, 'Erro no Gravador77') | Out-Null
}
