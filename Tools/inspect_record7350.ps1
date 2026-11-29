$p='C:/My project/Assets/Scenes/DarkCathedral_Catacombs.unity'
$s=Get-Content $p -Raw -Encoding UTF8
$c=$s.Split(([char]10)+'---'+[char]33)
$seg=$c[7349]
$seg|Select-String 'm_Name: (RoomInteraction|RoomInteractionUI|RunProgressUI|RoomMechanics|DungeonRoom|RoomInteractable|Floor3|SpriteSet|GameObject|Active|StaticEditor)' |%{
  Write-Host "  $_\[L$_.LineNumber]"
}
Write-Host '--- segment length ---'
Write-Host $seg.Length
