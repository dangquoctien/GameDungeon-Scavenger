$p='C:/My project/Assets/Scenes/DarkCathedral_Catacombs.unity'
$s=Get-Content $p -Raw -Encoding UTF8
$c=$s.Split(([char]10)+'---'+[char]33)
$need=('RoomInteraction','RoomInteractionUI','RunProgressUI','RoomMechanics','DungeonRoom','RoomInteractable','Floor3','SpriteSet','DungeonRoom_','Room_','Portal','StartPortal','ReturnToLobby','StartRun','BeginButtonSelect','SelectFloor','FloorThreeUnlocked','FloorThree','StartRun','currentFloor','floor3','tầng 3')
$idx=0
$out=@()
$c|%{
  if($_.Contains('m_Name:')){
    $name=$_.Trim()
    if($name -match '^\s*m_Name:\s*(.+)$'){
      $name=$matches[1].Trim()
      if($need -contains $name){
        $out+="$name : L$($idx+1)"
      }
    }
  }
  $idx++
}
Write-Host $out -Separator "`n"
$c|Select-String -Pattern 'm_Name: Floor|Floor3|floor3|FloorThree' |%{
  Write-Host "HITS L$_.LineNumber $_.Line"
}
$c|Select-String -Pattern 'm_Name: DarkCathedral_Catacombs' |%{
  Write-Host "DARK_HIT L$_.LineNumber $_.Line"
}
