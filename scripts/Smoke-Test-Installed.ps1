Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

$ErrorActionPreference = "Stop"

$installExe = "C:\Temp\LumaShiftTest\LumaShift.exe"

function Get-Root {
    [System.Windows.Automation.AutomationElement]::RootElement
}

function Find-WindowByProcessId {
    param([int]$ProcessId)

    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty,
        $ProcessId
    )

    return (Get-Root).FindFirst([System.Windows.Automation.TreeScope]::Children, $condition)
}

function Wait-WindowByProcessId {
    param(
        [int]$ProcessId,
        [int]$TimeoutSeconds = 10
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $window = Find-WindowByProcessId -ProcessId $ProcessId
        if ($window) {
            return $window
        }

        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)

    throw "Window for process $ProcessId did not appear."
}

function Wait-WindowByNameAndProcessId {
    param(
        [int]$ProcessId,
        [string]$Name,
        [int]$TimeoutSeconds = 10
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $children = (Get-Root).FindAll([System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.Condition]::TrueCondition)
        foreach ($child in $children) {
            try {
                if ($child.Current.ProcessId -eq $ProcessId -and $child.Current.Name -eq $Name) {
                    return $child
                }
            }
            catch {}
        }

        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)

    throw "Window '$Name' for process $ProcessId did not appear."
}

function Wait-DescendantByName {
    param(
        [System.Windows.Automation.AutomationElement]$Parent,
        [string]$Name,
        [System.Windows.Automation.ControlType]$ControlType = $null,
        [int]$TimeoutSeconds = 10
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $element = Find-ElementByName -Parent $Parent -Name $Name -ControlType $ControlType
        if ($element) {
            return $element
        }

        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)

    throw "Descendant '$Name' did not appear."
}

function Find-ElementByName {
    param(
        [System.Windows.Automation.AutomationElement]$Parent,
        [string]$Name,
        [System.Windows.Automation.ControlType]$ControlType = $null
    )

    $conditions = @(
        New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::NameProperty,
            $Name
        )
    )

    if ($ControlType) {
        $conditions += New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            $ControlType
        )
    }

    $condition = if ($conditions.Count -eq 1) {
        $conditions[0]
    }
    else {
        New-Object System.Windows.Automation.AndCondition($conditions)
    }

    return $Parent.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
}

function Invoke-Element {
    param([System.Windows.Automation.AutomationElement]$Element)

    $pattern = $null
    if (-not $Element.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$pattern)) {
        throw "Element '$($Element.Current.Name)' is not invokable."
    }

    $pattern.Invoke()
}

function Toggle-Element {
    param([System.Windows.Automation.AutomationElement]$Element)

    $pattern = $null
    if (-not $Element.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$pattern)) {
        throw "Element '$($Element.Current.Name)' is not toggleable."
    }

    $pattern.Toggle()
}

function Get-ToggleState {
    param([System.Windows.Automation.AutomationElement]$Element)

    $pattern = $null
    if (-not $Element.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$pattern)) {
        throw "Element '$($Element.Current.Name)' is not toggleable."
    }

    return $pattern.Current.ToggleState
}

function Get-TextSnapshot {
    param([System.Windows.Automation.AutomationElement]$Parent)

    $all = $Parent.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    $names = @()
    foreach ($el in $all) {
        try {
            if ($el.Current.Name) {
                $names += $el.Current.Name
            }
        }
        catch {}
    }

    return $names
}

function Close-Window {
    param([System.Windows.Automation.AutomationElement]$Window)

    $pattern = $null
    if ($Window.TryGetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern, [ref]$pattern)) {
        $pattern.Close()
    }
}

function Stop-LumaShift {
    Get-Process LumaShift -ErrorAction SilentlyContinue | Stop-Process -Force
}

function Launch-LumaShift {
    $proc = Start-Process $installExe -PassThru
    $window = Wait-WindowByProcessId -ProcessId $proc.Id
    Start-Sleep -Seconds 2
    return @{
        Process = $proc
        Window = $window
    }
}

$result = [ordered]@{
    EditorOpened = $false
    CoreActions = $false
    HotkeysOrShortcuts = $false
    SettingsPersistence = $false
    UiStatusUpdates = $false
    Notes = @()
}

Stop-LumaShift

$session = Launch-LumaShift
$window = $session.Window
$result.EditorOpened = ($window.Current.Name -eq "LumaShift")

$applyButton = Find-ElementByName -Parent $window -Name "Apply now" -ControlType ([System.Windows.Automation.ControlType]::Button)
$resetButton = Find-ElementByName -Parent $window -Name "Reset values" -ControlType ([System.Windows.Automation.ControlType]::Button)
$settingsButton = Find-ElementByName -Parent $window -Name "Settings" -ControlType ([System.Windows.Automation.ControlType]::Button)

if ($applyButton -and $resetButton -and $settingsButton) {
    $beforeSnapshot = Get-TextSnapshot -Parent $window
    Invoke-Element -Element $applyButton
    Start-Sleep -Seconds 1
    Invoke-Element -Element $resetButton
    $result.CoreActions = $true

    $afterApplySnapshot = Get-TextSnapshot -Parent $window
    $result.UiStatusUpdates = [bool](Compare-Object $beforeSnapshot $afterApplySnapshot)
}

Invoke-Element -Element $settingsButton
Start-Sleep -Seconds 1

$settingsWin = Wait-DescendantByName -Parent $window -Name "Settings" -ControlType ([System.Windows.Automation.ControlType]::Window)

if ($settingsWin) {
    $toggle = Find-ElementByName -Parent $settingsWin -Name "Send the window to the tray when minimized" -ControlType ([System.Windows.Automation.ControlType]::CheckBox)
    $save = Find-ElementByName -Parent $settingsWin -Name "Save" -ControlType ([System.Windows.Automation.ControlType]::Button)

    if ($toggle -and $save) {
        $initialState = Get-ToggleState -Element $toggle
        Toggle-Element -Element $toggle
        Start-Sleep -Milliseconds 300
        $toggledState = Get-ToggleState -Element $toggle
        Invoke-Element -Element $save
        Start-Sleep -Seconds 1

        Close-Window -Window $window
        Start-Sleep -Seconds 1
        Stop-LumaShift

        $session = Launch-LumaShift
        $window = $session.Window
        $settingsButton = Find-ElementByName -Parent $window -Name "Settings" -ControlType ([System.Windows.Automation.ControlType]::Button)
        Invoke-Element -Element $settingsButton
        Start-Sleep -Seconds 1

        $settingsWin = Wait-DescendantByName -Parent $window -Name "Settings" -ControlType ([System.Windows.Automation.ControlType]::Window)

        if ($settingsWin) {
            $toggle = Find-ElementByName -Parent $settingsWin -Name "Send the window to the tray when minimized" -ControlType ([System.Windows.Automation.ControlType]::CheckBox)
            $save = Find-ElementByName -Parent $settingsWin -Name "Save" -ControlType ([System.Windows.Automation.ControlType]::Button)
            $reopenedState = Get-ToggleState -Element $toggle
            $result.SettingsPersistence = ($reopenedState -eq $toggledState)

            Toggle-Element -Element $toggle
            Start-Sleep -Milliseconds 300
            Invoke-Element -Element $save
            Start-Sleep -Seconds 1
        }
    }
}

$desktopShortcut = "C:\Users\Public\Desktop\LumaShift.lnk"
$startMenuShortcut = "C:\ProgramData\Microsoft\Windows\Start Menu\Programs\LumaShift.lnk"
$result.HotkeysOrShortcuts = (Test-Path $desktopShortcut) -and (Test-Path $startMenuShortcut)

Close-Window -Window $window
Start-Sleep -Seconds 1
Stop-LumaShift

$result.GetEnumerator() | ForEach-Object {
    if ($_.Key -eq "Notes") {
        return
    }

    "{0}={1}" -f $_.Key, $_.Value
}
