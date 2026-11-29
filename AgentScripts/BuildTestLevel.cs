using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Rangabhoomi.Enemy;

public static class BuildTestLevel
{
    public static string Build()
    {
        // Start from SampleScene so Player, Dhanush, HUD Canvas, PauseCanvas, and EventSystem are preserved
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);

        var ground = GameObject.Find("Ground");
        if (ground == null) return "ERROR: Ground not found in SampleScene.unity";

        // Resize Ground to a 60x60 arena
        var mf = ground.GetComponent<MeshFilter>();
        bool isPlane = mf != null && mf.sharedMesh != null && mf.sharedMesh.name == "Plane";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = isPlane ? new Vector3(6f, 1f, 6f) : new Vector3(60f, 1f, 60f);

        // Remove any previous ArenaGeometry if re-running
        var oldArena = GameObject.Find("ArenaGeometry");
        if (oldArena != null) Object.DestroyImmediate(oldArena);

        var arenaRoot = new GameObject("ArenaGeometry");

        Material wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/GroundM.mat");
        if (wallMat == null)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            wallMat = new Material(urpLit) { color = new Color(0.28f, 0.30f, 0.35f) };
        }

        // Perimeter Walls (60x60 arena, height 4)
        CreateBox("Wall_North", arenaRoot.transform, new Vector3(0f, 2f, 30f), new Vector3(62f, 4f, 2f), wallMat);
        CreateBox("Wall_South", arenaRoot.transform, new Vector3(0f, 2f, -30f), new Vector3(62f, 4f, 2f), wallMat);
        CreateBox("Wall_East", arenaRoot.transform, new Vector3(30f, 2f, 0f), new Vector3(2f, 4f, 60f), wallMat);
        CreateBox("Wall_West", arenaRoot.transform, new Vector3(-30f, 2f, 0f), new Vector3(2f, 4f, 60f), wallMat);

        // Cover Pillars & LoS Blockers for testing FOV + Investigation
        CreateBox("CenterMonolith", arenaRoot.transform, new Vector3(0f, 2.5f, 0f), new Vector3(6f, 5f, 6f), wallMat);
        CreateBox("Cover_NW", arenaRoot.transform, new Vector3(-12f, 1.5f, 10f), new Vector3(6f, 3f, 2f), wallMat);
        CreateBox("Cover_NE", arenaRoot.transform, new Vector3(12f, 1.5f, 10f), new Vector3(6f, 3f, 2f), wallMat);
        CreateBox("Cover_SW", arenaRoot.transform, new Vector3(-12f, 1.5f, -10f), new Vector3(6f, 3f, 2f), wallMat);
        CreateBox("Cover_SE", arenaRoot.transform, new Vector3(12f, 1.5f, -10f), new Vector3(6f, 3f, 2f), wallMat);
        CreateBox("Pillar_West", arenaRoot.transform, new Vector3(-18f, 2f, 0f), new Vector3(3f, 4f, 3f), wallMat);
        CreateBox("Pillar_East", arenaRoot.transform, new Vector3(18f, 2f, 0f), new Vector3(3f, 4f, 3f), wallMat);

        // Position Player in South Courtyard facing North
        var player = GameObject.Find("Player");
        if (player != null)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = new Vector3(0f, 1.1f, -23f);
            player.transform.rotation = Quaternion.identity;
            if (cc != null) cc.enabled = true;
        }

        // Bake NavMeshSurface on Ground
        var surface = ground.GetComponent<NavMeshSurface>();
        if (surface == null) surface = ground.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();

        // Recreate PatrolPoints around the arena corridors
        var oldPatrol = GameObject.Find("PatrolPoints");
        if (oldPatrol != null) Object.DestroyImmediate(oldPatrol);

        var patrolRoot = new GameObject("PatrolPoints");
        Vector3[] patrolCoords = new[]
        {
            new Vector3(-22f, 0f, -18f),
            new Vector3(22f, 0f, -18f),
            new Vector3(22f, 0f, 0f),
            new Vector3(22f, 0f, 18f),
            new Vector3(0f, 0f, 20f),
            new Vector3(-22f, 0f, 18f),
            new Vector3(-22f, 0f, 0f),
            new Vector3(0f, 0f, 10f)
        };

        var patrolTransforms = new Transform[patrolCoords.Length];
        for (int i = 0; i < patrolCoords.Length; i++)
        {
            var pt = new GameObject("PatrolPoint_" + (i + 1));
            pt.transform.SetParent(patrolRoot.transform);
            Vector3 pos = patrolCoords[i];
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                pos = hit.position;
            pt.transform.position = pos;
            pt.AddComponent<PatrolPointGizmo>();
            patrolTransforms[i] = pt.transform;
        }

        // Reposition Enemies around the North & Mid arena on the NavMesh
        Vector3[] enemySpawns = new[]
        {
            new Vector3(-16f, 0f, 16f),
            new Vector3(16f, 0f, 16f),
            new Vector3(0f, 0f, 18f),
            new Vector3(-20f, 0f, 2f),
            new Vector3(20f, 0f, 2f),
            new Vector3(0f, 0f, -4f)
        };

        var enemies = Object.FindObjectsByType<EnemyHealth>();
        for (int i = 0; i < enemies.Length; i++)
        {
            var go = enemies[i].gameObject;
            Vector3 spawnPos = enemySpawns[i % enemySpawns.Length];
            if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                spawnPos = hit.position;

            var agent = go.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.Warp(spawnPos);
            }
            else
            {
                go.transform.position = spawnPos;
            }
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var ai = go.GetComponent<EnemyAI>();
            if (ai != null)
            {
                var so = new SerializedObject(ai);
                if (player != null)
                    so.FindProperty("target").objectReferenceValue = player.transform;

                var pointsProp = so.FindProperty("patrolPoints");
                pointsProp.arraySize = patrolTransforms.Length;
                for (int p = 0; p < patrolTransforms.Length; p++)
                    pointsProp.GetArrayElementAtIndex(p).objectReferenceValue = patrolTransforms[p];

                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Save as TestLevel.unity
        string testScenePath = "Assets/Scenes/TestLevel.unity";
        EditorSceneManager.SaveScene(scene, testScenePath);

        // Ensure TestLevel.unity is in EditorBuildSettings
        var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool hasTestLevel = false;
        for (int i = 0; i < buildScenes.Count; i++)
        {
            if (buildScenes[i].path == testScenePath)
            {
                hasTestLevel = true;
                break;
            }
        }
        if (!hasTestLevel)
        {
            buildScenes.Add(new EditorBuildSettingsScene(testScenePath, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
        }

        AssetDatabase.SaveAssets();
        return "Built " + testScenePath + " with 60x60 arena, cover pillars, 8 patrol points, " + enemies.Length + " enemies, and baked NavMesh.";
    }

    private static void CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.isStatic = true;
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null)
            mr.sharedMaterial = mat;
    }
}
