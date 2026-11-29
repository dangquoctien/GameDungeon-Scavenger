$p='C:/My project/Assets/Scenes/DarkCathedral_Catacombs.unity'
$s=Get-Content $p -Raw -Encoding UTF8
$a=$s.Split(([char]10)+'---'+[char]33)
$fb=$a|Select-String 'DarkCathedral'
$fl=$a|Select-String -Pattern 'm_Name: Floor'
$fs=$a|Select-String 'DungeonCleaner'
Write-Host 'full_level_names_total' $fb.Count
Write-Host 'full_floor_names_total' $fl.Count
Write-Host 'full_script_identifiers_total' $fs.Count
$fh=0; $sh=0
$fb|%{
  $i=$_.LineNumber
  $seg=$a[$i]
  if($seg.Contains('m_Name: DarkCathedral'))
  {
    $f=$seg|Select-String 'm_Name:'
    if($f){$fh++}
    $seg|Select-String 'm_Name:|m_EditorClassIdentifier:|m_CallbackLayers' |%{Write-Host "  L$v=$_" -ForegroundColor Yellow}
  }
}
Write-Host 'DarkCathedral_head_count' $fh
Write-Host 'script_id_regions' $fs.Count
