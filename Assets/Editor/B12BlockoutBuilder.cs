using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class B12BlockoutBuilder
{
    private const string Generated = "Assets/Art/Environments/B12/Generated/";

    public static string Build()
    {
        var scene = SceneManager.GetSceneByPath("Assets/Scenes/B12_ContainmentShift.unity");
        if (!scene.IsValid() || !scene.isLoaded) return "B12 scene is not loaded.";
        SceneManager.SetActiveScene(scene);
        var prior = GameObject.Find("B12_ContainmentShift");
        if (prior != null) UnityEngine.Object.DestroyImmediate(prior);
        AssetDatabase.Refresh();

        Tile MakeTile(string name, Color color)
        {
            var png = Generated + name + ".png";
            if (!System.IO.File.Exists(png))
            {
                var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                texture.name = name;
                var pixels = new Color[256];
                for (var i = 0; i < pixels.Length; i++) pixels[i] = color;
                texture.SetPixels(pixels);
                texture.Apply();
                System.IO.File.WriteAllBytes(png, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(png);
            if (importer.textureType != TextureImporterType.Sprite || importer.spritePixelsPerUnit != 16 || importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 16;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var tilePath = Generated + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = name;
                AssetDatabase.CreateAsset(tile, tilePath);
            }
            tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
            tile.color = Color.white;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        var floor = MakeTile("B12_Floor", new Color(.18f, .21f, .23f));
        var corridor = MakeTile("B12_Corridor", new Color(.22f, .24f, .25f));
        var wall = MakeTile("B12_ConcreteWall", new Color(.11f, .14f, .16f));
        var glass = MakeTile("B12_Glass", new Color(.12f, .35f, .39f));
        var ore = MakeTile("B12_Ore", new Color(.68f, .42f, .12f));
        var crystal = MakeTile("B12_Crystal", new Color(.55f, .18f, .82f));
        var player = MakeTile("B12_SpawnMarker", new Color(.95f, .72f, .12f));
        var kol = MakeTile("B12_KOLMarker", new Color(.1f, .9f, .48f));
        var enemy = MakeTile("B12_EnemyMarker", new Color(.9f, .12f, .13f));
        var hide = MakeTile("B12_HideMarker", new Color(.15f, .62f, .46f));
        var exit = MakeTile("B12_ExitMarker", new Color(.1f, .92f, .5f));

        var root = new GameObject("B12_ContainmentShift");
        var gridObject = new GameObject("Grid");
        gridObject.transform.SetParent(root.transform, false);
        gridObject.AddComponent<Grid>().cellSize = Vector3.one;

        Tilemap NewMap(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(gridObject.transform, false);
            go.AddComponent<TilemapRenderer>();
            return go.GetComponent<Tilemap>();
        }

        var ground = NewMap("Ground");
        var walls = NewMap("Walls");
        var points = NewMap("PointsOfInterest");
        if (ground == null || walls == null || points == null || floor == null || corridor == null)
            return $"B12 tilemap setup failed: ground={ground}, walls={walls}, points={points}, floor={floor}, corridor={corridor}";
        var walk = new bool[32, 24];
        void Rect(int x0, int y0, int x1, int y1)
        {
            for (var y = y0; y <= y1; y++) for (var x = x0; x <= x1; x++) walk[x, y] = true;
        }
        Rect(1, 8, 10, 16); Rect(1, 1, 10, 6); Rect(12, 8, 21, 16);
        Rect(23, 8, 30, 16); Rect(12, 18, 21, 22); Rect(23, 18, 30, 22); Rect(1, 18, 10, 22);
        Rect(4, 6, 6, 8); Rect(10, 11, 12, 13); Rect(21, 11, 23, 13);
        Rect(15, 16, 17, 18); Rect(26, 16, 28, 18); Rect(4, 16, 6, 18); Rect(10, 19, 12, 21);
        for (var y = 0; y < 24; y++) for (var x = 0; x < 32; x++)
            if (walk[x, y]) ground.SetTile(new Vector3Int(x, y, 0), (x + y) % 7 == 0 ? corridor : floor);

        for (var y = -1; y <= 24; y++) for (var x = -1; x <= 32; x++)
        {
            if (x >= 0 && x < 32 && y >= 0 && y < 24 && walk[x, y]) continue;
            var near = false;
            for (var dy = -1; dy <= 1; dy++) for (var dx = -1; dx <= 1; dx++)
            {
                var xx = x + dx; var yy = y + dy;
                if (xx >= 0 && xx < 32 && yy >= 0 && yy < 24 && walk[xx, yy]) near = true;
            }
            if (near) walls.SetTile(new Vector3Int(x, y, 0), y == 16 && x >= 12 && x <= 21 ? glass : wall);
        }
        void Put(Tile tile, int x, int y) => points.SetTile(new Vector3Int(x, y, 0), tile);
        Put(player, 2, 10); Put(kol, 16, 14);
        Put(enemy, 14, 14); Put(enemy, 25, 14); Put(enemy, 27, 12); Put(enemy, 16, 19); Put(enemy, 26, 20);
        Put(ore, 5, 8); Put(ore, 5, 20); Put(ore, 3, 8); Put(ore, 13, 8); Put(ore, 3, 20);
        Put(crystal, 15, 21); Put(crystal, 18, 3); Put(crystal, 28, 15);
        Put(hide, 5, 3); Put(hide, 8, 19); Put(hide, 26, 12); Put(hide, 7, 16); Put(hide, 16, 10);
        Put(exit, 29, 22);

        var collider = walls.gameObject.AddComponent<TilemapCollider2D>();
        collider.compositeOperation = Collider2D.CompositeOperation.Merge;
        walls.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        walls.gameObject.AddComponent<CompositeCollider2D>();

        var cameraObject = new GameObject("B12_Camera");
        cameraObject.transform.SetParent(root.transform, false);
        cameraObject.transform.position = new Vector3(15.5f, 11.5f, -10);
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 13.5f;
        camera.backgroundColor = new Color(.035f, .045f, .055f);
        camera.tag = "MainCamera";

        var title = new GameObject("B12_Blockout_Title");
        title.transform.SetParent(root.transform, false);
        title.transform.position = new Vector3(1, 23, 0);
        var label = title.AddComponent<TextMesh>();
        label.text = "B-12  //  CONTAINMENT SHIFT";
        label.characterSize = .35f; label.fontSize = 48; label.color = new Color(.1f, .95f, .55f);
        label.anchor = TextAnchor.UpperLeft;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "Built B-12 32x24 tilemap blockout with floor/wall/POI layers, composite wall collision and camera.";
    }
}
