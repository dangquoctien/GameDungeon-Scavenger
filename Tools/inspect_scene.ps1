$p='C:/My project/Assets/Scenes/DarkCathedral_Catacombs.unity'
$s=Get-Content $p -Raw -Encoding UTF8
$n=$s.Length
$a=$s.Split(([char]10)+'---'+[char]33)
$b=$s.Split(([char]10)+'---')
Write-Host 'TOTAL' $n
Write-Host 'record_starts' $a.Length
Write-Host 'any_markers' $b.Length
