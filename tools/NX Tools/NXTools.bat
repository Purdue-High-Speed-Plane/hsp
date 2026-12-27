<# : batch part. Double-click this file from inside the HSP_NX folder.
@echo off
set "NXT_HERE=%~dp0"
set "NXT_SELF=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command "iex (Get-Content -LiteralPath $env:NXT_SELF -Raw)"
exit /b
#>
# PowerShell part: shows a popup to add or remove the HSP NX tools.
# "Add" sets UGII_USER_DIR (your Windows account only, no admin) to this folder.
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()
$title = 'HSP NX Tools'
$name  = 'UGII_USER_DIR'
function Msg($text, $icon = 'Information') {
    [void][System.Windows.Forms.MessageBox]::Show($text, $title, 'OK', $icon)
}
try {
    $here    = $env:NXT_HERE.TrimEnd('\')
    $current = [Environment]::GetEnvironmentVariable($name, 'User')

    if (-not (Test-Path -LiteralPath (Join-Path $here 'startup\hsp_airfoil.rtb'))) {
        Msg "Could not find startup\hsp_airfoil.rtb next to this file.`n`nRun it from inside the HSP_NX folder, not from a zip or Downloads." 'Error'
        return
    }

    if (-not $current)            { $status = 'NX tools are NOT installed on this account.' }
    elseif ($current -ieq $here)  { $status = 'NX tools are installed and use this folder.' }
    else                          { $status = "NX tools currently point at a different folder:`n$current" }

    $form = New-Object System.Windows.Forms.Form
    $form.Text = $title
    $form.FormBorderStyle = 'FixedDialog'
    $form.StartPosition = 'CenterScreen'
    $form.MaximizeBox = $false
    $form.MinimizeBox = $false
    $form.TopMost = $true
    $form.ClientSize = New-Object System.Drawing.Size(480, 200)

    $label = New-Object System.Windows.Forms.Label
    $label.Location = New-Object System.Drawing.Point(15, 15)
    $label.Size = New-Object System.Drawing.Size(450, 130)
    $label.Text = "$status`n`nAdd: NX shows the HSP tab, using`n$here`n`nRemove: NX goes back to normal."
    $form.Controls.Add($label)

    $buttons = @(
        @{ Text = 'Add';    Result = 'Yes';    X = 195 },
        @{ Text = 'Remove'; Result = 'No';     X = 290 },
        @{ Text = 'Cancel'; Result = 'Cancel'; X = 385 }
    )
    foreach ($b in $buttons) {
        $btn = New-Object System.Windows.Forms.Button
        $btn.Text = $b.Text
        $btn.DialogResult = $b.Result
        $btn.Location = New-Object System.Drawing.Point($b.X, 158)
        $btn.Size = New-Object System.Drawing.Size(85, 28)
        $form.Controls.Add($btn)
        if ($b.Text -eq 'Add')    { $form.AcceptButton = $btn }
        if ($b.Text -eq 'Cancel') { $form.CancelButton = $btn }
    }

    switch ($form.ShowDialog()) {
        'Yes' {
            if ($current -and ($current -ine $here)) {
                $ok = [System.Windows.Forms.MessageBox]::Show("Replace`n$current`nwith`n$here ?", $title, 'YesNo', 'Question')
                if ($ok -ne 'Yes') { return }
            }
            [Environment]::SetEnvironmentVariable($name, $here, 'User')
            Msg "NX tools added.`n`nClose NX completely and start it again, then look for the HSP tab in Modeling."
        }
        'No' {
            if (-not $current) { Msg 'NX tools were not installed. Nothing to remove.'; return }
            [Environment]::SetEnvironmentVariable($name, $null, 'User')
            Msg "NX tools removed.`n`nClose NX completely and start it again."
        }
    }
}
catch {
    Msg ("Something went wrong:`n`n" + $_.Exception.Message) 'Error'
}
