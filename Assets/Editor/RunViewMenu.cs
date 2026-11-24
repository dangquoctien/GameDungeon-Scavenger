using UnityEngine;using UnityEditor;using DungeonCleaner.Systems;
public static class RunViewMenu {
 [MenuItem("Dungeon Cleaner/Test View/Hiện bảng chết")]static void Defeat(){GameManager.Instance?.TriggerGameOver("Test");}
 [MenuItem("Dungeon Cleaner/Test View/Hiện bảng thắng")]static void Victory(){GameManager.Instance?.TriggerVictory(true);}
 [MenuItem("Dungeon Cleaner/Test View/Hiện bảng nâng cấp")]static void Upgrade(){GameManager.Instance?.upgradeUI?.ShowUpgradeSelection();}
 [MenuItem("Dungeon Cleaner/Test View/Hiện bảng chết",true)]
 [MenuItem("Dungeon Cleaner/Test View/Hiện bảng thắng",true)]
 [MenuItem("Dungeon Cleaner/Test View/Hiện bảng nâng cấp",true)]
 static bool CanShow()=>EditorApplication.isPlaying&&GameManager.Instance!=null;
}