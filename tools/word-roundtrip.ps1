param(
    [Parameter(Mandatory = $true)][string]$PdfIn,
    [Parameter(Mandatory = $true)][string]$DocxOut,
    [Parameter(Mandatory = $true)][string]$DocxIn,
    [Parameter(Mandatory = $true)][string]$PdfOut
)

$ErrorActionPreference = 'Stop'
$word = $null

function Close-WordDocument($document) {
    if ($document -ne $null) {
        $document.Close($false)
        [System.Runtime.InteropServices.Marshal]::ReleaseComObject($document) | Out-Null
    }
}

try {
    $word = New-Object -ComObject Word.Application
    $word.Visible = $false
    $word.DisplayAlerts = 0
    $word.Options.ConfirmConversions = $false

    # 1. PDF -> DOCX, so the imported characters can be inspected as UTF-8 XML.
    $imported = $word.Documents.Open($PdfIn, $false, $true, $false)
    try {
        $imported.SaveAs2($DocxOut, 16)   # 16 = wdFormatDocumentDefault (.docx)
        Write-Output ("pdf-import pages=" + $imported.ComputeStatistics(2))
    }
    finally {
        Close-WordDocument $imported
    }

    # 2. DOCX -> PDF with Word's own layout engine.
    $document = $word.Documents.Open($DocxIn, $false, $true, $false)
    try {
        $document.ExportAsFixedFormat($PdfOut, 17)   # 17 = wdFormatPDF
        Write-Output ("docx-export pages=" + $document.ComputeStatistics(2))
    }
    finally {
        Close-WordDocument $document
    }
}
finally {
    if ($word -ne $null) {
        $word.Quit()
        [System.Runtime.InteropServices.Marshal]::ReleaseComObject($word) | Out-Null
    }
    [GC]::Collect()
    [GC]::WaitForPendingFinalizers()
}
