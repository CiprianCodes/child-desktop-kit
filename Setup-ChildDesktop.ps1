<#
  Turns on the Windows "child desktop" (child session): a second desktop of your own
  account that opens in a window. Run once; it asks for administrator rights.
  -CheckOnly : only say whether it is on, change nothing.
#>
param([switch]$CheckOnly)
$ErrorActionPreference = 'Stop'

Add-Type -Namespace ChildDesktop -Name Wts -MemberDefinition @'
[DllImport("wtsapi32.dll", SetLastError = true)] public static extern bool WTSEnableChildSessions(bool enable);
[DllImport("wtsapi32.dll", SetLastError = true)] public static extern bool WTSIsChildSessionsEnabled(out bool enabled);
'@

function Test-ChildDesktop {
    $on = $false
    [void][ChildDesktop.Wts]::WTSIsChildSessionsEnabled([ref]$on)
    $on
}

if ($CheckOnly) {
    if (Test-ChildDesktop) { 'Child desktop: on' } else { 'Child desktop: off' }
    exit
}

$edition = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion').EditionID
if ($edition -like 'Core*') {
    Write-Host "Windows Home can't do this. It needs Windows 10 or 11 Pro, Enterprise or Education (this PC: $edition)." -ForegroundColor Red
    Read-Host 'Press Enter to close' | Out-Null
    exit 1
}

$me = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $me.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    try {
        # Ask Windows for administrator rights and run this script again.
        Start-Process powershell.exe -Verb RunAs -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`""
    } catch {
        Write-Host 'Setup needs administrator rights. Run it again and click Yes.' -ForegroundColor Red
        Read-Host 'Press Enter to close' | Out-Null
    }
    exit
}

try {
    # 1. The Remote Desktop service must be allowed to start (it is, unless someone turned it off).
    if ((Get-Service TermService).StartType -eq 'Disabled') {
        Set-Service TermService -StartupType Manual
        'Allowed the Remote Desktop service to start.'
    }

    # 2. Turn on the child desktop.
    if (-not (Test-ChildDesktop)) {
        if (-not [ChildDesktop.Wts]::WTSEnableChildSessions($true)) {
            throw "Windows refused (error $([Runtime.InteropServices.Marshal]::GetLastWin32Error()))."
        }
    }
    if (-not (Test-ChildDesktop)) { throw 'It is still off after turning it on.' }
    'Child desktop: on'

    # 3. Let a minimized Remote Desktop window keep drawing (the usual Windows fix).
    $key = 'HKCU:\Software\Microsoft\Terminal Server Client'
    if (-not (Test-Path $key)) { New-Item $key | Out-Null }
    New-ItemProperty $key -Name RemoteDesktop_SuppressWhenMinimized -Value 2 -PropertyType DWord -Force | Out-Null
    'Minimized windows keep drawing: on'

    Write-Host "`nDone. Now double-click '2 - Open child desktop'." -ForegroundColor Green
} catch {
    Write-Host "`nSetup failed: $($_.Exception.Message)" -ForegroundColor Red
}
Read-Host 'Press Enter to close' | Out-Null
