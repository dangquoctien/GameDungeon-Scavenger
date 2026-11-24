using UnityEditor;
using UnityEngine;
using DungeonCleaner.Player;

public static class CharacterLoadoutMenu
{
    [MenuItem("Dungeon Cleaner/Character/Knight")] public static void Knight(){Select("Knight");}
    [MenuItem("Dungeon Cleaner/Character/Rogue")] public static void Rogue(){Select("Rogue");}
    [MenuItem("Dungeon Cleaner/Character/Witch")] public static void Witch(){Select("Witch");}
    [MenuItem("Dungeon Cleaner/Character/Assassin")] public static void Assassin(){Select("Assassin");}
    private static void Select(string name)
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("Stop Play Mode before choosing a character.");return;}
        var player=Object.FindFirstObjectByType<CharacterLoadout>();
        if(player==null)return;
        var definition=AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/ScriptableObjects/Characters/CD_"+name+".asset");
        if(definition==null)return;
        Undo.RegisterFullObjectHierarchyUndo(player.gameObject,"Choose "+name);
        player.character=definition;player.ApplyDefinition();
        EditorUtility.SetDirty(player);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Selection.activeGameObject=player.gameObject;
    }
}
