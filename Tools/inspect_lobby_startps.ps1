$p='C:/My project/Assets/Scenes/Lobby.unity'
$s=Get-Content $p -Raw -Encoding UTF8
$c=$s.Split(([char]10)+'---'+[char]33)
for($i=2020;$i -lt 2045;$i++){
  $line=$c[$i]
  if($line.Trim()){
    Write-Host "L$($i+1) $line"
  }
}
$c|Select-String -Pattern 'm_Name: StartRun|m_MethodName: StartRun' |%{
  Write-Host "HIT L$_.LineNumber $_.Line"
}
$c|Select-String -Pattern 'm_Name: StartPortal' |%{
  Write-Host "SP_L$_.LineNumber $_.Line"
}
