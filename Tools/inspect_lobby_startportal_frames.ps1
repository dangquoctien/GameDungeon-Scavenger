$p='C:/My project/Assets/Scenes/Lobby.unity'
$s=Get-Content $p -Raw -Encoding UTF8
$c=$s.Split(([char]10)+'---'+[char]33)
$start=0
$end=0
$c|Select-String -Pattern 'StartPortal' |%{
  $start=$_.LineNumber
}
$c|Select-String -Pattern 'm_MethodName: StartRun' |%{
  $end=$_.LineNumber
}
Write-Host "SP $start END $end"
for($i=$start;$i -le $end;$i++){
  if($c[$i].Trim()){
    Write-Host "L$($i+1) $($c[$i])"
  }
}
