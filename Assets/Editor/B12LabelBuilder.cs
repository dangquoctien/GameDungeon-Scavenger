using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class B12LabelBuilder
{
    public static string Build()
    {
        var scene = SceneManager.GetSceneByPath("Assets/Scenes/B12_ContainmentShift.unity");
        if (!scene.IsValid() || !scene.isLoaded) return "B12 scene is not loaded.";
        SceneManager.SetActiveScene(scene);
        var root = GameObject.Find("B12_ContainmentShift");
        if (root == null) return "B12 root object not found.";
        var camera = GameObject.Find("B12_Camera");
        if (camera != null) camera.transform.SetParent(root.transform, true);
        var title = GameObject.Find("B12_Blockout_Title");
        if (title != null) title.transform.SetParent(root.transform, true);
        void Label(string objectName, string words, int x, int y, Color color, float size = .13f)
        {
            var old = GameObject.Find(objectName);
            if (old != null) { old.transform.SetParent(root.transform, true); return; }
            var go = new GameObject(objectName);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.SetParent(root.transform, false);
            go.transform.position = new Vector3(x + .5f, y + .13f, -.2f);
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = words; mesh.characterSize = size; mesh.fontSize = 32;
            mesh.color = color; mesh.anchor = TextAnchor.LowerCenter;
            go.GetComponent<MeshRenderer>().sortingOrder = 20;
        }
        Label("Label_PlayerSpawn", "#4471", 2, 10, new Color(1f,.88f,.38f));
        Label("Label_KOL", "KOL", 16, 14, new Color(.2f,1f,.62f));
        Label("Label_Slime_Observation", "DS-001", 14, 14, new Color(1f,.48f,.42f));
        Label("Label_Slime_Incubator", "DS-001", 25, 14, new Color(1f,.48f,.42f));
        Label("Label_Drone", "DS-300", 27, 12, new Color(1f,.48f,.42f));
        Label("Label_Goblin", "DS-047", 16, 19, new Color(1f,.48f,.42f));
        Label("Label_Shadow", "DS-088", 26, 20, new Color(.78f,.48f,1f));
        Label("Label_Exit", "RUT LUI", 29, 22, new Color(.2f,1f,.62f));
        Label("Room_Reception", "A / TIEP NHAN", 1, 15, Color.white, .11f);
        Label("Room_Storage", "B / KHO BAO HO", 1, 5, Color.white, .11f);
        Label("Room_Observation", "C / QUAN SAT", 12, 15, Color.white, .11f);
        Label("Room_Incubator", "D / NUOI CAY", 23, 15, Color.white, .11f);
        Label("Room_Sample", "E / KHO MAU", 12, 21, Color.white, .11f);
        Label("Room_Quarantine", "F / CACH LY", 23, 21, Color.white, .11f);
        Label("Room_Service", "G / SERVICE", 1, 21, Color.white, .11f);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Added room and gameplay labels to B12.";
    }
}
