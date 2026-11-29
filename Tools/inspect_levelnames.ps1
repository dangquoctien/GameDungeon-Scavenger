$p='C:/My project/Assets/Scenes/DarkCathedral_Catacombs.unity'
$s=Get-Content $p -Raw -Encoding UTF8
$c=$s.Split(([char]10)+'---'+[char]33)
Write-Host 'records' $c.Length
$names=$c|Select-String 'm_Name:'
Write-Host 'm_Name lines' $names.Count
$names|Select-Object -First 30 |%{
  Write-Host "  L$_.LineNumber $_.Line"
}
