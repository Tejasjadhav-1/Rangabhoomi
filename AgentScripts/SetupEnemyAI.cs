using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Rangabhoomi.Enemy;

public static class SetupEnemyAI
{
    public static string Build()
    {
        string scenePath = "Assets/Scenes/SampleScene.unity";
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // 1. Add NavMeshSurface on Ground and bake
        var ground = GameObject.Find("Ground");
        if (ground == null)
        {
            return "ERROR: Ground GameObject not found in SampleScene.unity";
        }

        var surface = ground.GetComponent<NavMeshSurface>();
        if (surface == null)
        {
            surface = ground.AddComponent<NavMeshSurface>();
        }
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();

        // 2. Create PatrolPoints around the NavMesh
        var oldPatrol = GameObject.Find("PatrolPoints");
        if (oldPatrol != null) Object.DestroyImmediate(oldPatrol);

        var patrolRoot = new GameObject("PatrolPoints");
        Vector3[] candidateOffsets = new[]
        {
            new Vector3(-12f, 0f, -12f),
            new Vector3(12f, 0f, -12f),
            new Vector3(12f, 0f, 12f),
            new Vector3(-12f, 0f, 12f),
            new Vector3(0f, 0f, 18f),
            new Vector3(0f, 0f, -18f)
        };
        var patrolTransforms = new Transform[candidateOffsets.Length];
        for (int i = 0; i < candidateOffsets.Length; i++)
        {
            var pt = new GameObject("PatrolPoint_" + (i + 1));
            pt.transform.SetParent(patrolRoot.transform);
            Vector3 pos = ground.transform.position + candidateOffsets[i];
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 10f, NavMesh.AllAreas))
            {
                pos = hit.position;
            }
            pt.transform.position = pos;
            pt.AddComponent<PatrolPointGizmo>();
            patrolTransforms[i] = pt.transform;
        }

        // 3. Configure all EnemyHealth objects with NavMeshAgent + EnemyAI
        var enemies = Object.FindObjectsByType<EnemyHealth>();
        var player = Object.FindAnyObjectByType<PlayerMovement>();
        Transform playerTransform = player != null ? player.transform : GameObject.Find("Player")?.transform;

        int configured = 0;
        for (int i = 0; i < enemies.Length; i++)
        {
            GameObject go = enemies[i].gameObject;

            // Validation check #8: Rigidbody on NavMeshAgent must be kinematic
            var rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
            }

            var agent = go.GetComponent<NavMeshAgent>();
            if (agent == null)
            {
                agent = go.AddComponent<NavMeshAgent>();
            }
            agent.agentTypeID = surface.agentTypeID;
            agent.speed = 2.5f;
            agent.angularSpeed = 360f;
            agent.acceleration = 12f;
            agent.stoppingDistance = 1.8f;

            var ai = go.GetComponent<EnemyAI>();
            if (ai == null)
            {
                ai = go.AddComponent<EnemyAI>();
            }

            var so = new SerializedObject(ai);
            if (playerTransform != null)
            {
                so.FindProperty("target").objectReferenceValue = playerTransform;
            }
            var pointsProp = so.FindProperty("patrolPoints");
            pointsProp.arraySize = patrolTransforms.Length;
            for (int p = 0; p < patrolTransforms.Length; p++)
            {
                pointsProp.GetArrayElementAtIndex(p).objectReferenceValue = patrolTransforms[p];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            configured++;
        }

        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.SaveAssets();
        return "Baked NavMeshSurface on Ground and configured " + configured + " enemies with NavMeshAgent + EnemyAI.";
    }
}
