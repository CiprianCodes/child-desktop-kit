<#
  Opens your child desktop in a window. Start your game and your macro INSIDE that window.
  - Resize the window as you like: the child desktop keeps its own size (1920x1080 unless changed).
  - Keep it open while a game runs: closing it disconnects the child desktop, and games can crash.
#>
param(
    [int]$Width = 1920,
    [int]$Height = 1080,
    [int]$CloseAfterSeconds = 0   # for testing: close the window by itself after this many seconds
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
try {
    Add-Type -Path (Join-Path $PSScriptRoot 'ChildDesktop.cs') -ReferencedAssemblies System.Windows.Forms, System.Drawing, Microsoft.CSharp, System.Core
    [ChildDesktop.Viewer]::UseSharpPixels()
    $viewer = New-Object ChildDesktop.Viewer $Width, $Height
    $viewer.Log = [Action[string]] { param($m) Write-Host "$(Get-Date -Format HH:mm:ss) $m" }
    if ($CloseAfterSeconds -gt 0) {
        $viewer.AskBeforeClosing = $false
        $timer = New-Object System.Windows.Forms.Timer
        $timer.Interval = $CloseAfterSeconds * 1000
        $timer.add_Tick({ $timer.Stop(); $viewer.Close() })
        $timer.Start()
    }
    [System.Windows.Forms.Application]::Run($viewer)
} catch {
    [System.Windows.Forms.MessageBox]::Show("Could not open the child desktop:`n$($_.Exception.Message)", 'Child desktop') | Out-Null
}
