$p='C:/My project/Assets/Scenes/DarkCathedral_Catacombs.unity'
$s=Get-Content $p -Raw -Encoding UTF8
$c=$s.Split(([char]10)+'---'+[char]33)
$hit=$c|Select-String 'm_Name: DarkCathedral_Catacombs'
Write-Host 'dark_name_count' $hit.Count
$idx=0
$hit|%{
  $i=$_.LineNumber
  $seg=$c[$i]
  Write-Host "--- record_$i ---"
  $seg|Select-String 'm_Name: (DarkCathedral_Catacombs|RoomInteraction|RunProgressUI|RoomMechanics|DungeonRoom|RoomInteractionUI|Floor3|SpriteSet|GameObject)' |%{
    Write-Host "  $_\[L$_.LineNumber]"
  }
}
