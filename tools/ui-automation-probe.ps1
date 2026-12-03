# UI Automation probe for DawatiHub's Arabic text fields and language switch.
#
# Run against an already-running DawatiHub desktop process. The probe drives a real WPF
# TextBox through Windows UI Automation and the keyboard, and records only lengths, offsets
# and boolean results -- never the record contents.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\ui-automation-probe.ps1 `
#       -ResultPath D:\DawatiForensics\working\ui-evidence\ui-automation-probe.json
#
# Requires: Windows UI Automation (UIAutomationClient/UIAutomationTypes) and PowerShell 5.1+.

param(
    [string]$ResultPath = "$PSScriptRoot\..\ui-automation-probe.json",
    [string]$ProcessName = 'DawatiHub',
    [string]$ScreenshotPath = ''
)

$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class UiProbeWin32 {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
}
"@

function Find-ById($root, $automationId) {
    $all = $root.FindAll(
        [System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.Condition]::TrueCondition)
    foreach ($e in $all) {
        if ($e.Current.AutomationId -eq $automationId) { return $e }
    }
    return $null
}

function Get-Value($box) {
    return $box.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
}

function Get-CaretOffset($box) {
    $tp = $box.GetCurrentPattern([System.Windows.Automation.TextPattern]::Pattern)
    $sel = $tp.GetSelection()
    if ($sel.Length -eq 0) { return $null }
    # Text from the document start to the caret start is the caret offset.
    $range = $tp.DocumentRange.Clone()
    $ep = [System.Windows.Automation.Text.TextPatternRangeEndpoint]
    $range.MoveEndpointByRange($ep::End, $sel[0], $ep::Start)
    return $range.GetText(-1).Length
}

function Send-Keys($keys) {
    [System.Windows.Forms.SendKeys]::SendWait($keys)
    Start-Sleep -Milliseconds 400
}

$process = Get-Process $ProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $process) { throw "process '$ProcessName' is not running" }

[UiProbeWin32]::SetForegroundWindow($process.MainWindowHandle) | Out-Null
Start-Sleep -Milliseconds 500

$root = [System.Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
$steps = New-Object System.Collections.Generic.List[object]

# 1. Activate the Records area, then the Names destination through the contextual selector.
$area = Find-ById $root 'NavRecords'
if ($area) {
    $area.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Milliseconds 800
}
$nav = Find-ById $root 'NavNames'
if ($nav) {
    $nav.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Seconds 2
}
$steps.Add([ordered]@{ step = 'select Records area and Names destination'; ok = ($null -ne $area) -and ($null -ne $nav) })

$box = Find-ById $root 'NamePart1Box'
if (-not $box) { throw 'NamePart1Box was not found' }

$arabic = [char]0x0623 + [char]0x062D + [char]0x0645 + [char]0x062F + ' ' + [char]0x0645 + [char]0x062D + [char]0x0645 + [char]0x062F

# 2. Clear the field.
$box.SetFocus()
Start-Sleep -Milliseconds 300
Send-Keys '^a'
Send-Keys '{DELETE}'
$steps.Add([ordered]@{
    step = 'clear field'
    length = (Get-Value $box).Length
    ok = ((Get-Value $box).Length -eq 0)
})

# 3. Paste Arabic through the clipboard (IME composition is a separate, manual check).
Set-Clipboard -Value $arabic
Send-Keys '^v'
$afterPaste = Get-Value $box
$caretAfterPaste = Get-CaretOffset $box
$steps.Add([ordered]@{
    step = 'paste Arabic'
    exact = ($afterPaste -ceq $arabic)
    length = $afterPaste.Length
    caretOffset = $caretAfterPaste
    ok = ($afterPaste -ceq $arabic) -and ($caretAfterPaste -eq $arabic.Length)
})

# 4. Backspace removes exactly one code unit from the end.
Send-Keys '{BACKSPACE}'
$afterBackspace = Get-Value $box
$caretAfterBackspace = Get-CaretOffset $box
$steps.Add([ordered]@{
    step = 'backspace'
    length = $afterBackspace.Length
    caretOffset = $caretAfterBackspace
    ok = ($afterBackspace.Length -eq $arabic.Length - 1) -and
         ($afterBackspace -ceq $arabic.Substring(0, $arabic.Length - 1)) -and
         ($caretAfterBackspace -eq $arabic.Length - 1)
})

# 5. Ctrl+A selects the whole value.
Send-Keys '^a'
$tp = $box.GetCurrentPattern([System.Windows.Automation.TextPattern]::Pattern)
$sel = $tp.GetSelection()
$selectedText = $sel[0].GetText(-1)
$steps.Add([ordered]@{
    step = 'select all'
    selectedLength = $selectedText.Length
    ok = ($selectedText -ceq $afterBackspace)
})

# 6. Typing Latin over an Arabic selection replaces it, and the caret follows the new text.
Send-Keys 'Ahmad'
$afterLatin = Get-Value $box
$caretAfterLatin = Get-CaretOffset $box
$steps.Add([ordered]@{
    step = 'type Latin over selection'
    exact = ($afterLatin -ceq 'Ahmad')
    caretOffset = $caretAfterLatin
    ok = ($afterLatin -ceq 'Ahmad') -and ($caretAfterLatin -eq 5)
})

# 7. Mixed-script paste keeps both runs intact.
$mixed = 'Ahmad ' + $arabic
Set-Clipboard -Value $mixed
Send-Keys '^a'
Send-Keys '^v'
$afterMixed = Get-Value $box
$steps.Add([ordered]@{
    step = 'paste mixed Arabic/Latin'
    exact = ($afterMixed -ceq $mixed)
    length = $afterMixed.Length
    ok = ($afterMixed -ceq $mixed)
})

# 8. A content-aware bidi search box accepts the same text.
$search = Find-ById $root 'NameSearchBox'
if ($search) {
    $search.SetFocus()
    Start-Sleep -Milliseconds 300
    Send-Keys '^a'
    Send-Keys '^v'
    $searchValue = Get-Value $search
    $steps.Add([ordered]@{
        step = 'search box mixed paste'
        exact = ($searchValue -ceq $mixed)
        ok = ($searchValue -ceq $mixed)
    })
}

# 9. Navigating away and back must preserve unsaved form and filter values.
$partBefore = Get-Value $box
$searchBefore = Get-Value $search
$preparation = Find-ById $root 'NavPreparation'
if ($preparation) {
    $preparation.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Milliseconds 800
}
$records = Find-ById $root 'NavRecords'
if ($records) {
    $records.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Milliseconds 800
}
$names = Find-ById $root 'NavNames'
if ($names) {
    $names.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Milliseconds 800
}
$boxBack = Find-ById $root 'NamePart1Box'
$searchBack = Find-ById $root 'NameSearchBox'
$partAfter = if ($boxBack) { Get-Value $boxBack } else { $null }
$searchAfter = if ($searchBack) { Get-Value $searchBack } else { $null }
$steps.Add([ordered]@{
    step = 'navigate away and back preserves typed values'
    partPreserved = ($partAfter -ceq $partBefore)
    searchPreserved = ($searchAfter -ceq $searchBefore)
    ok = ($partAfter -ceq $partBefore) -and ($searchAfter -ceq $searchBefore)
})

# 10. Switching language must preserve the page, the typed value and the caret offset.
$beforeSwitch = Get-Value $boxBack
$caretBeforeSwitch = Get-CaretOffset $boxBack
$arabicButton = Find-ById $root 'LanguageArabicButton'
if ($arabicButton) {
    $arabicButton.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Seconds 2
}
$boxAfterArabic = Find-ById $root 'NamePart1Box'
$navAfterArabic = Find-ById $root 'NavNames'
$arabicValue = Get-Value $boxAfterArabic
$arabicCaret = Get-CaretOffset $boxAfterArabic
$navSelected = $null -ne $navAfterArabic -and
    $navAfterArabic.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected
$steps.Add([ordered]@{
    step = 'switch to Arabic preserves page and text'
    textPreserved = ($arabicValue -ceq $beforeSwitch)
    caretPreserved = ($arabicCaret -eq $caretBeforeSwitch)
    pagePreserved = $navSelected
    ok = ($arabicValue -ceq $beforeSwitch) -and ($arabicCaret -eq $caretBeforeSwitch) -and $navSelected
})

$englishButton = Find-ById $root 'LanguageEnglishButton'
if ($englishButton) {
    $englishButton.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Seconds 2
}
$boxAfterEnglish = Find-ById $root 'NamePart1Box'
$englishValue = Get-Value $boxAfterEnglish
$steps.Add([ordered]@{
    step = 'switch back to English preserves text'
    textPreserved = ($englishValue -ceq $beforeSwitch)
    ok = ($englishValue -ceq $beforeSwitch)
})

if ($ScreenshotPath) {
    $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bmp = New-Object System.Drawing.Bitmap($bounds.Width, $bounds.Height)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
    $bmp.Save($ScreenshotPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $bmp.Dispose()
}

$result = [ordered]@{
    process = $process.Id
    window = $process.MainWindowTitle
    measuredAtUtc = (Get-Date).ToUniversalTime().ToString('o')
    steps = $steps.ToArray()
    pass = @($steps | Where-Object { -not $_.ok }).Count -eq 0
    screenshot = $ScreenshotPath
}

$directory = Split-Path $ResultPath -Parent
if ($directory) { New-Item -ItemType Directory -Force -Path $directory | Out-Null }
$json = $result | ConvertTo-Json -Depth 5
[System.IO.File]::WriteAllText($ResultPath, $json, (New-Object System.Text.UTF8Encoding($false)))

Write-Output "result: $ResultPath"
foreach ($step in $steps) {
    Write-Output ("{0} | {1}" -f $(if ($step.ok) { 'PASS' } else { 'FAIL' }), $step.step)
}
