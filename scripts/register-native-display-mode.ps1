$ErrorActionPreference='Stop'
$agent=Join-Path $env:ProgramFiles 'niguang\Niguang.Agent.exe'
$status=& $agent status | ConvertFrom-Json
if(-not $status.Ok -or $status.State -ne 'idle'){throw 'End remote control before registering a display mode.'}
$doctor=& $agent doctor | ConvertFrom-Json
$physical=@($doctor.display.targets | Where-Object {$_.name -ne 'VDD by MTT'})
if($physical.Count -ne 1){throw 'Expected one active physical display.'}
$file='C:\VirtualDisplayDriver\vdd_settings.xml'
[xml]$xml=Get-Content -LiteralPath $file
$modes=$xml.SelectSingleNode('/vdd_settings/resolutions')
$width=[int]$physical[0].width;$height=[int]$physical[0].height
$existing=@($modes.SelectNodes('resolution') | Where-Object {$_.width -eq [string]$width -and $_.height -eq [string]$height -and $_.refresh_rate -eq '60'})
if(-not $existing.Count){
    Copy-Item -LiteralPath $file -Destination ($file+'.before-live-switch') -Force
    $mode=$xml.CreateElement('resolution')
    foreach($entry in @(@('width',[string]$width),@('height',[string]$height),@('refresh_rate','60'))){$element=$xml.CreateElement($entry[0]);$element.InnerText=$entry[1];[void]$mode.AppendChild($element)}
    [void]$modes.AppendChild($mode);$xml.Save($file)
    $driver=@(Get-PnpDevice -Class Display -Status OK | Where-Object FriendlyName -eq 'Virtual Display Driver')
    if($driver.Count -ne 1){throw 'Expected one VDD device'}
    & pnputil.exe /restart-device $driver[0].InstanceId | Out-Null
    if($LASTEXITCODE -ne 0){Copy-Item -LiteralPath ($file+'.before-live-switch') -Destination $file -Force;throw 'VDD restart failed; configuration rolled back'}
}
Write-Output ('Registered VDD mode '+$width+'x'+$height+' at 60 Hz')
