$ErrorActionPreference='Stop'
$config='C:\VirtualDisplayDriver\vdd_settings.xml'
$backup=$config+'.before-niguang-mobile'
if(-not (Test-Path -LiteralPath $backup)){Copy-Item -LiteralPath $config -Destination $backup}
$xml=New-Object System.Xml.XmlDocument
$xml.Load($config)
$resolutions=$xml.SelectSingleNode('/vdd_settings/resolutions')
if(-not $resolutions){throw 'VDD resolution section not found'}
$added=0
$removed=0
foreach($mode in @($resolutions.SelectNodes('resolution'))){if($mode.width -in @('1440','1760','1280')){[void]$resolutions.RemoveChild($mode);$removed++}}
for($height=544;$height -le 848;$height+=16){
    $existing=@($resolutions.SelectNodes('resolution') | Where-Object {$_.width -eq '1280' -and $_.height -eq [string]$height -and $_.refresh_rate -eq '60'})
    if($existing.Count){continue}
    $mode=$xml.CreateElement('resolution')
    foreach($entry in @(@('width','1280'),@('height',[string]$height),@('refresh_rate','60'))){$node=$xml.CreateElement($entry[0]);$node.InnerText=$entry[1];[void]$mode.AppendChild($node)}
    [void]$resolutions.AppendChild($mode);$added++
}
if($added -or $removed){
    $xml.Save($config)
    $devices=@(Get-PnpDevice -Class Display -Status OK | Where-Object {$_.FriendlyName -eq 'Virtual Display Driver'})
    if($devices.Count -ne 1){Copy-Item -LiteralPath $backup -Destination $config -Force;throw 'Expected exactly one Virtual Display Driver'}
    & pnputil.exe /restart-device $devices[0].InstanceId | Out-Null
    if($LASTEXITCODE -ne 0){Copy-Item -LiteralPath $backup -Destination $config -Force;throw 'Could not refresh Virtual Display Driver'}
}
@{ok=$true;added=$added;mobileWidth=1280;heights='544 to 848, step 16';refreshRate=60;existingIpadModesPreserved=$true} | ConvertTo-Json
