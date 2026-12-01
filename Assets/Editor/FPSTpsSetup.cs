using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// One-shot editor utility: wires up AimPoint, TPSCameraController, and CameraModeSwitcher
/// onto the Player hierarchy in the currently open scene.
/// Run via menu: Rangabhoomi → Setup FPS-TPS Switch
/// </summary>
public static class FPSTpsSetup
{
    [MenuItem("Rangabhoomi/Setup FPS-TPS Switch")]
    public static void Run()
    {
        // ── 1. Find Player root ───────────────────────────────────────────────
        var playerMov = Object.FindAnyObjectByType<PlayerMovement>();
        if (playerMov == null)
        {
            Debug.LogError("[FPSTpsSetup] PlayerMovement not found in scene.");
            return;
        }
        GameObject player = playerMov.gameObject;
        Debug.Log("[FPSTpsSetup] Found player: " + player.name);

        // ── 2. Find or create AimPoint child ──────────────────────────────────
        Transform aimPointT = player.transform.Find("AimPoint");
        if (aimPointT == null)
        {
            var go = new GameObject("AimPoint");
            go.transform.SetParent(player.transform);
            go.transform.localPosition = new Vector3(0f, 1.65f, 0f); // eye height
            go.transform.localRotation = Quaternion.identity;
            aimPointT = go.transform;
            Debug.Log("[FPSTpsSetup] Created AimPoint child at eye height.");
        }

        // Add AimPoint component if missing
        if (aimPointT.GetComponent<AimPoint>() == null)
        {
            aimPointT.gameObject.AddComponent<AimPoint>();
            Debug.Log("[FPSTpsSetup] Added AimPoint component.");
        }

        // ── 3. Find FPS camera rig (the Camera child) ─────────────────────────
        var cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("[FPSTpsSetup] No main Camera found.");
            return;
        }

        // The FPS rig is the Camera's parent (or Camera itself if no intermediate)
        Transform fpsRig = cam.transform.parent;
        if (fpsRig == null || fpsRig == player.transform)
        {
            // Create FPS rig
            var fpsRigGo = new GameObject("FPSCameraRig");
            fpsRigGo.transform.SetParent(player.transform);
            fpsRigGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            fpsRigGo.transform.localRotation = Quaternion.identity;
            cam.transform.SetParent(fpsRigGo.transform);
            cam.transform.localPosition = Vector3.zero;
            cam.transform.localRotation = Quaternion.identity;
            fpsRig = fpsRigGo.transform;
            Debug.Log("[FPSTpsSetup] Created FPSCameraRig.");
        }
        Debug.Log("[FPSTpsSetup] FPS rig: " + fpsRig.name);

        // ── 4. Add TPSCameraController on Player root ─────────────────────────
        var tpsCam = player.GetComponent<TPSCameraController>();
        if (tpsCam == null)
        {
            tpsCam = player.AddComponent<TPSCameraController>();
            Debug.Log("[FPSTpsSetup] Added TPSCameraController.");
        }

        // ── 5. Add CameraModeSwitcher on Player root ──────────────────────────
        var switcher = player.GetComponent<CameraModeSwitcher>();
        if (switcher == null)
        {
            switcher = player.AddComponent<CameraModeSwitcher>();
            Debug.Log("[FPSTpsSetup] Added CameraModeSwitcher.");
        }

        // ── 6. Wire CameraModeSwitcher fields via SerializedObject ────────────
        var so = new SerializedObject(switcher);

        var fpsRigProp       = so.FindProperty("fpsRig");
        var camLookProp      = so.FindProperty("cameraLook");
        var tpsCtrlProp      = so.FindProperty("tpsController");

        if (fpsRigProp  != null) fpsRigProp.objectReferenceValue  = fpsRig;
        if (camLookProp != null) camLookProp.objectReferenceValue  = cam.GetComponent<CameraLook>();
        if (tpsCtrlProp != null) tpsCtrlProp.objectReferenceValue  = tpsCam;

        so.ApplyModifiedProperties();

        // ── 7. Wire TPSCameraController pivot ─────────────────────────────────
        var soTps = new SerializedObject(tpsCam);
        var pivotProp = soTps.FindProperty("pivotTarget");
        if (pivotProp != null) pivotProp.objectReferenceValue = player.transform;
        soTps.ApplyModifiedProperties();

        // ── 8. Mark dirty and save ────────────────────────────────────────────
        EditorUtility.SetDirty(player);
        EditorSceneManager.MarkSceneDirty(player.scene);
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("[FPSTpsSetup] ✅ FPS-TPS switch wired up! Press V in Play mode to switch.");
        EditorUtility.DisplayDialog("FPS-TPS Setup",
            "✅ Done!\n\n" +
            "• AimPoint child created at eye height\n" +
            "• TPSCameraController added to Player\n" +
            "• CameraModeSwitcher added to Player\n\n" +
            "Press V in Play mode to switch perspective.\n\n" +
            "Assign Body Renderers in CameraModeSwitcher if you have a player mesh.",
            "OK");
    }
}
