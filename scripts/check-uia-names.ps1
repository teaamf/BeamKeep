#Requires -Version 7.0
# Accessibility case uia-names-and-states (automated part): opens the real settings UI through
# tools/BeamKeep.UiReview against its synthetic store under artifacts\ (never the user's
# settings), visits every navigation page and checks UI Automation names and keyboard reach.
# It cannot judge Narrator wording, contrast, DPI or focus order; those stay manual.
param([string]$Mode = 'configured')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_CLI_HOME = Join-Path $root '.cache\dotnet'
$env:NUGET_PACKAGES = Join-Path $root '.cache\nuget'
$dotnet = Join-Path $root '.tools\dotnet\dotnet.exe'
$project = Join-Path $root 'tools\BeamKeep.UiReview\BeamKeep.UiReview.csproj'
& $dotnet restore $project -r win-x64 --locked-mode --nologo | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Locked restore failed for the UI review tool.' }
& $dotnet build $project --no-restore --nologo -v q | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'UI review tool build failed.' }
$exe = Join-Path $root 'tools\BeamKeep.UiReview\bin\Debug\net10.0-windows\BeamKeep.UiReview.exe'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$A = [System.Windows.Automation.AutomationElement]
$interactive = @('Button', 'Edit', 'ComboBox', 'CheckBox', 'RadioButton', 'ListItem', 'Hyperlink', 'TabItem', 'MenuItem', 'Slider', 'Spinner', 'SplitButton', 'TreeItem', 'DataItem')
$failures = [Collections.Generic.List[string]]::new(); $warnings = [Collections.Generic.List[string]]::new()
$seen = @{}; $controls = 0

function Get-Elements($element) {
    $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
    $stack = [Collections.Generic.Stack[object]]::new(); $stack.Push($element)
    while ($stack.Count) {
        $current = $stack.Pop(); $current
        $child = $walker.GetFirstChild($current)
        while ($child) { $stack.Push($child); $child = $walker.GetNextSibling($child) }
    }
}
function Test-Page([string]$page, $window) {
    foreach ($element in Get-Elements $window) {
        $c = $element.Current
        $type = $c.ControlType.ProgrammaticName.Replace('ControlType.', '')
        if ($c.IsOffscreen) { continue }
        # Standard WPF scrollbar parts (line/page buttons, thumb) are unnamed by design; the
        # ScrollBar itself is exposed through the Scroll and RangeValue patterns.
        $parent = [System.Windows.Automation.TreeWalker]::ControlViewWalker.GetParent($element)
        if ($parent -and $parent.Current.ControlType -eq [System.Windows.Automation.ControlType]::ScrollBar) { continue }
        $key = "$page|$type|$($c.Name)|$($c.AutomationId)"
        if ($seen.ContainsKey($key)) { continue }; $seen[$key] = $true
        if ($type -in $interactive) {
            $script:controls++
            if ([string]::IsNullOrWhiteSpace($c.Name)) { $failures.Add("$page : $type without an accessible name (id '$($c.AutomationId)')") }
            elseif ($c.IsEnabled -and !$c.IsKeyboardFocusable -and $type -notin @('ListItem', 'TreeItem', 'DataItem', 'MenuItem')) { $failures.Add("$page : enabled $type '$($c.Name)' is not keyboard focusable") }
        }
        elseif ($c.IsKeyboardFocusable -and [string]::IsNullOrWhiteSpace($c.Name) -and $type -ne 'Window') { $warnings.Add("$page : focusable $type has no name (announced as '$($type.ToLowerInvariant())')") }
    }
}

$process = Start-Process -FilePath $exe -ArgumentList $Mode -PassThru
try {
    $deadline = [DateTime]::UtcNow.AddSeconds(30)
    do { Start-Sleep -Milliseconds 200; $process.Refresh() } while ($process.MainWindowHandle -eq 0 -and [DateTime]::UtcNow -lt $deadline)
    if ($process.MainWindowHandle -eq 0) { throw 'Settings window did not appear.' }
    $pages = @('Home', 'Capture · Quick capture', 'Places · Destinations', 'Rules · Website rules', 'Browser setup', 'Help and recovery')
    $homeCondition = [System.Windows.Automation.AndCondition]::new(
        [System.Windows.Automation.PropertyCondition]::new($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button),
        [System.Windows.Automation.PropertyCondition]::new($A::NameProperty, 'Home'))
    $window = $null
    $readyDeadline = [DateTime]::UtcNow.AddSeconds(15)
    do {
        try {
            $window = $A::FromHandle($process.MainWindowHandle)
            if ($window -and $window.FindFirst([System.Windows.Automation.TreeScope]::Children, $homeCondition)) { break }
        } catch { }
        Start-Sleep -Milliseconds 150
    } while ([DateTime]::UtcNow -lt $readyDeadline)
    if (!$window) { throw 'Settings UIA root did not initialize.' }
    foreach ($page in $pages) {
        $condition = [System.Windows.Automation.AndCondition]::new(
            [System.Windows.Automation.PropertyCondition]::new($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button),
            [System.Windows.Automation.PropertyCondition]::new($A::NameProperty, $page))
        $button = $window.FindFirst([System.Windows.Automation.TreeScope]::Children, $condition)
        if (!$button) { $failures.Add("navigation button '$page' not found"); continue }
        $button.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 700
        Test-Page $page $window
    }
}
finally { if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() } }

$report = [ordered]@{ generatedAtUtc = [DateTimeOffset]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ'); mode = $Mode; interactiveControls = $controls; failures = @($failures); warnings = @($warnings | Sort-Object -Unique)
    limitations = 'Automated UIA names and keyboard reach only; Narrator, focus order, contrast and DPI need manual review.' }
$out = Join-Path $root 'artifacts\production\uia-audit.json'
New-Item -ItemType Directory -Path (Split-Path $out) -Force | Out-Null
$report | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $out -Encoding utf8NoBOM
$report.warnings | ForEach-Object { "WARN $_" }
$failures | ForEach-Object { "FAIL $_" }
if ($failures.Count) { throw "UI Automation audit failed with $($failures.Count) problem(s)." }
Write-Output "PASS UI Automation names and keyboard reach: $controls interactive controls across $($pages.Count) pages ($Mode)"
