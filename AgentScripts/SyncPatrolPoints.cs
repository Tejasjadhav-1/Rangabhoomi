using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rangabhoomi.Enemy;

public static class SyncPatrolPoints
{
    public static string Run()
    {
        var gizmos = Object.FindObjectsByType<PatrolPointGizmo>();
        var points = new Transform[gizmos.Length];
        for (int i = 0; i < gizmos.Length; i++)
        {
            points[i] = gizmos[i].transform;
        }

        var enemies = Object.FindObjectsByType<EnemyAI>();
        for (int i = 0; i < enemies.Length; i++)
        {
            var so = new SerializedObject(enemies[i]);
            var prop = so.FindProperty("patrolPoints");
            prop.arraySize = points.Length;
            for (int p = 0; p < points.Length; p++)
            {
                prop.GetArrayElementAtIndex(p).objectReferenceValue = points[p];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.SaveOpenScenes();
        return "Synced " + points.Length + " remaining patrol points to " + enemies.Length + " remaining enemies and saved scene.";
    }
}
