# Navigation probe for the Phase 4.1 top bar.
#
# It selects every destination through the primary top bar and the contextual sub-navigation,
# compares the page title with the navigation item's own accessible label, and checks that the
# five primary items are laid out in the correct visual order for the current language.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\navigation-probe.ps1 `
#       -ResultPath D:\DawatiForensics\working\ui-phase4\navigation-probe-ar.json
#
# Run it once in English and once in Arabic. It does not switch language itself.

param(
    [string]$ResultPath = "$PSScriptRoot\..\navigation-probe.json",
    [string]$ProcessName = 'DawatiHub'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

$process = Get-Process $ProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $process) { throw "process '$ProcessName' is not running" }

$root = [System.Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
$isArabic = $root.Current.Name -match '[\u0600-\u06FF]'

function Find-ById($automationId) {
    $all = $root.FindAll(
        [System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.Condition]::TrueCondition)
    foreach ($e in $all) {
        if ($e.Current.AutomationId -eq $automationId) { return $e }
    }
    return $null
}

function Select-ById($automationId) {
    $e = Find-ById $automationId
    if (-not $e) { return $false }
    $e.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Milliseconds 700
    return $true
}

function Page-Title {
    $e = Find-ById 'PageTitleText'
    if ($e) { return $e.Current.Name }
    return ''
}

$steps = New-Object System.Collections.Generic.List[object]

function Check-Destination($navigationId, $labelId) {
    $nav = Find-ById $labelId
    $expected = if ($nav) { $nav.Current.Name } else { '' }
    $selected = Select-ById $navigationId
    $actual = Page-Title
    $deadline = (Get-Date).AddSeconds(2)
    while ($actual -ne $expected -and (Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 200
        $actual = Page-Title
    }
    if ($actual -ne $expected -and $selected) {
        # One retry covers a page whose data load delayed the title refresh.
        Select-ById $navigationId | Out-Null
        Start-Sleep -Milliseconds 500
        $actual = Page-Title
    }
    $steps.Add([ordered]@{
        destination = $navigationId
        label = $expected
        pageTitle = $actual
        ok = $selected -and ($actual -eq $expected)
    })
}

# Overview -> Home.
Check-Destination 'NavOverview' 'NavOverview'

# Records -> Categories, Families, Names.
Select-ById 'NavRecords' | Out-Null
Check-Destination 'NavCategories' 'NavCategories'
Check-Destination 'NavFamilies' 'NavFamilies'
Check-Destination 'NavNames' 'NavNames'

# Preparation -> Selection, Numbering.
Select-ById 'NavPreparation' | Out-Null
Check-Destination 'NavSelection' 'NavSelection'
Check-Destination 'NavNumbering' 'NavNumbering'

# Documents.
Check-Destination 'NavDocuments' 'NavDocuments'

# System -> Backups, Settings.
Select-ById 'NavSystem' | Out-Null
Check-Destination 'NavBackup' 'NavBackup'
Check-Destination 'NavSettings' 'NavSettings'

# Visual order of the five primary items.
$primaryIds = @('NavOverview', 'NavRecords', 'NavPreparation', 'NavDocuments', 'NavSystem')
$positions = @{}
foreach ($id in $primaryIds) {
    $e = Find-ById $id
    if ($e) { $positions[$id] = $e.Current.BoundingRectangle.X }
}

$ordered = $positions.Keys | Sort-Object { $positions[$_] }
$expectedOrder = if ($isArabic) {
    @('NavSystem', 'NavDocuments', 'NavPreparation', 'NavRecords', 'NavOverview')
} else {
    $primaryIds
}
$orderOk = ($ordered -join '|') -eq ($expectedOrder -join '|')

$steps.Add([ordered]@{
    destination = 'primary visual order'
    label = if ($isArabic) { 'RTL (descending X)' } else { 'LTR (ascending X)' }
    pageTitle = ($ordered -join ', ')
    ok = $orderOk
})

$result = [ordered]@{
    process = $process.Id
    window = $process.MainWindowTitle
    language = if ($isArabic) { 'ar' } else { 'en' }
    measuredAtUtc = (Get-Date).ToUniversalTime().ToString('o')
    steps = $steps.ToArray()
    pass = @($steps | Where-Object { -not $_.ok }).Count -eq 0
}

$directory = Split-Path $ResultPath -Parent
if ($directory) { New-Item -ItemType Directory -Force -Path $directory | Out-Null }
[System.IO.File]::WriteAllText(
    $ResultPath,
    ($result | ConvertTo-Json -Depth 5),
    (New-Object System.Text.UTF8Encoding($false)))

Write-Output "result: $ResultPath ($($result.language))"
foreach ($step in $steps) {
    Write-Output ("{0} | {1} -> {2}" -f $(if ($step.ok) { 'PASS' } else { 'FAIL' }), $step.destination, $step.pageTitle)
}
