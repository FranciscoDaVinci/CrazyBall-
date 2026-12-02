#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Copia el Canvas de Level 1 sobre Level 2 y Level 3, y reengancha refs de escena.
/// Menú: CrazyBall → Sync Level Canvas From Level 1
/// </summary>
public static class SyncLevelCanvasFromLevel1
{
    const string Level1 = "Assets/Scenes/Level 1.unity";
    const string PrefabPath = "Assets/Art/Prefab/LevelCanvasFromLevel1.prefab";
    static readonly string[] Targets =
    {
        "Assets/Scenes/Level 2.unity",
        "Assets/Scenes/Level 3.unity",
    };

    [MenuItem("CrazyBall/Sync Level Canvas From Level 1")]
    public static void Sync()
    {
        if (!Application.isBatchMode)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
        }
        else
        {
            EditorSceneManager.SaveOpenScenes();
        }

        EditorSceneManager.OpenScene(Level1, OpenSceneMode.Single);
        var srcCanvas = FindCanvas();
        if (srcCanvas == null)
        {
            Fail("No encontré Canvas en Level 1.");
            return;
        }

        Directory.CreateDirectory("Assets/Art/Prefab");
        PrefabUtility.SaveAsPrefabAsset(srcCanvas.gameObject, PrefabPath);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Fail("No pude crear el prefab del Canvas.");
            return;
        }

        int ok = 0;
        foreach (var path in Targets)
        {
            if (!File.Exists(path))
                continue;

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var oldCanvas = FindCanvas();
            if (oldCanvas != null)
                Object.DestroyImmediate(oldCanvas.gameObject);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = "Canvas";
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            RebindSceneRefs(instance);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            ok++;
            Debug.Log($"[SyncLevelCanvas] Synced {path}");
        }

        EditorSceneManager.OpenScene(Level1, OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        string msg = $"Canvas de Level 1 copiado a {ok} escena(s). Prefab: {PrefabPath}";
        Debug.Log("[SyncLevelCanvas] " + msg);
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog("Sync Canvas", msg + "\nRevisá joystick / botones en Play.", "OK");
    }

    static void Fail(string msg)
    {
        Debug.LogError("[SyncLevelCanvas] " + msg);
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog("Sync Canvas", msg, "OK");
        if (Application.isBatchMode)
            EditorApplication.Exit(1);
    }

    static Canvas FindCanvas()
    {
        foreach (var c in Object.FindObjectsOfType<Canvas>(true))
        {
            if (c != null && c.gameObject.name == "Canvas" && c.transform.parent == null)
                return c;
        }

        return Object.FindObjectOfType<Canvas>();
    }

    static void RebindSceneRefs(GameObject canvas)
    {
        var levelManager = Object.FindObjectOfType<LevelManager>();
        var buttons = Object.FindObjectOfType<Buttons>();
        var controlManager = Object.FindObjectOfType<ControlManager>();
        var tutorialManager = Object.FindObjectOfType<TutorialManager>();
        var gameRespawns = Object.FindObjectsOfType<GameRespawn>(true);
        var movPlayers = Object.FindObjectsOfType<MovPlayer>(true);

        var jump = FindDeep(canvas.transform, "Jump");
        var dash = FindDeep(canvas.transform, "Dash");
        var joystick = canvas.GetComponentInChildren<VirtualJoystick>(true);
        var joystickRoot = FindDeep(canvas.transform, "Joystick")
            ?? FindDeep(canvas.transform, "JoystickBG")
            ?? (joystick != null ? joystick.transform.root : null);
        if (joystick != null && joystickRoot == null)
            joystickRoot = joystick.transform;

        var pauseMenu = FindDeep(canvas.transform, "PauseMenu");
        var openAd = FindDeep(canvas.transform, "OpenAd")
            ?? FindDeep(canvas.transform, "AdPanel")
            ?? FindDeep(canvas.transform, "Reward");

        var tutorialPanel = FindDeep(canvas.transform, "Tutorial");
        TMP_Text tutorialText = null;
        if (tutorialPanel != null)
            tutorialText = tutorialPanel.GetComponentInChildren<TMP_Text>(true);

        if (buttons != null)
        {
            var so = new SerializedObject(buttons);
            if (jump != null) so.FindProperty("jumpButton").objectReferenceValue = jump.gameObject;
            if (dash != null) so.FindProperty("dashButton").objectReferenceValue = dash.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        if (controlManager != null && joystickRoot != null)
        {
            var so = new SerializedObject(controlManager);
            var prop = so.FindProperty("joystickUI");
            if (prop != null)
            {
                prop.objectReferenceValue = joystickRoot.gameObject;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        foreach (var mov in movPlayers)
        {
            if (mov == null || joystick == null) continue;
            var so = new SerializedObject(mov);
            var prop = so.FindProperty("moveJoystick");
            if (prop != null)
            {
                prop.objectReferenceValue = joystick;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        foreach (var respawn in gameRespawns)
        {
            if (respawn == null || openAd == null) continue;
            var so = new SerializedObject(respawn);
            var prop = so.FindProperty("openAd");
            if (prop != null)
            {
                prop.objectReferenceValue = openAd.gameObject;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        if (tutorialManager != null)
        {
            var so = new SerializedObject(tutorialManager);
            if (tutorialPanel != null)
                so.FindProperty("tutorialPanel").objectReferenceValue = tutorialPanel.gameObject;
            if (tutorialText != null)
                so.FindProperty("tutorialText").objectReferenceValue = tutorialText;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Re-engancha OnClick → LevelManager / Buttons cuando el target quedó roto.
        foreach (var btn in canvas.GetComponentsInChildren<Button>(true))
        {
            if (btn == null) continue;
            var so = new SerializedObject(btn);
            var calls = so.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            if (calls == null) continue;

            for (int i = 0; i < calls.arraySize; i++)
            {
                var call = calls.GetArrayElementAtIndex(i);
                var targetProp = call.FindPropertyRelative("m_Target");
                var typeProp = call.FindPropertyRelative("m_TargetAssemblyTypeName");
                if (targetProp == null || typeProp == null) continue;

                string typeName = typeProp.stringValue ?? "";
                if (targetProp.objectReferenceValue != null)
                    continue;

                if (typeName.StartsWith("LevelManager") && levelManager != null)
                    targetProp.objectReferenceValue = levelManager;
                else if (typeName.StartsWith("Buttons") && buttons != null)
                    targetProp.objectReferenceValue = buttons;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Pause button suele pasar PauseMenu como argumento.
        foreach (var btn in canvas.GetComponentsInChildren<Button>(true))
        {
            if (btn == null || pauseMenu == null || levelManager == null) continue;
            if (btn.gameObject.name.IndexOf("Pause", System.StringComparison.OrdinalIgnoreCase) < 0
                && btn.gameObject.name.IndexOf("Continue", System.StringComparison.OrdinalIgnoreCase) < 0
                && btn.gameObject.name.IndexOf("Resume", System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            var so = new SerializedObject(btn);
            var calls = so.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            if (calls == null) continue;
            for (int i = 0; i < calls.arraySize; i++)
            {
                var call = calls.GetArrayElementAtIndex(i);
                var method = call.FindPropertyRelative("m_MethodName");
                var args = call.FindPropertyRelative("m_Arguments");
                if (method == null || args == null) continue;
                string methodName = method.stringValue ?? "";
                if (methodName != "Pause" && methodName != "Resume") continue;
                var objArg = args.FindPropertyRelative("m_ObjectArgument");
                if (objArg != null)
                    objArg.objectReferenceValue = pauseMenu.gameObject;
                var targetProp = call.FindPropertyRelative("m_Target");
                if (targetProp != null && targetProp.objectReferenceValue == null)
                    targetProp.objectReferenceValue = levelManager;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == name)
                return child;
        }

        return null;
    }
}
#endif
