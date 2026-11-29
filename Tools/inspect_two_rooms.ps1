$p='C:/My project/Assets/Scenes/DarkCathedral_Catacombs.unity'
$s=Get-Content $p -Raw -Encoding UTF8
$c=$s.Split(([char]10)+'---'+[char]33)
for($i=0;$i -lt $c.Length;$i++){
  $line=$c[$i]
  if($line -match '^\s*m_Name:\s*(.+)$'){
    $nm=$matches[1].Trim()
    if($nm -match '^(Room|Floor)[0-9]'){
      Write-Host "L$($i+1) $nm"
    }
  }
}
$c|Select-String -Pattern 'm_Name: Room[0-9]|m_Name: RoomInteractable|DungeonRoom_|RoomInteractionUI' |%{
  Write-Host "H_$($_.LineNumber) $($_.Line)"
}
