$p='C:/My project/Assets/Scenes/DarkCathedral_Catacombs.unity'
$s=Get-Content $p -Raw -Encoding UTF8
$c=$s.Split(([char]10)+'---'+[char]33)
$names=$c|Select-String 'm_Name:'
$names|Select-Object -Last 30 |%{
  Write-Host "  L$_.LineNumber $_.Line"
}
$c|Select-String -Pattern 'm_Name: (RoomInteraction|RoomInteractionUI|RunProgressUI|RoomMechanics|DungeonRoom|RoomInteractable)' |%{
  Write-Host "HIT L$_.LineNumber $_.Line"
}
