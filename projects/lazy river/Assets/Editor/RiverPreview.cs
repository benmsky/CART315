using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// shows a river in the scene + game tab while not playing
// gets thrown out right before play so the real one can build
[InitializeOnLoad]
public static class RiverPreview
{
    static RiverPreview()
    {
        EditorApplication.delayCall += Show;
        EditorSceneManager.sceneOpened += (scene, mode) => Show();
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) Clear();
            if (state == PlayModeStateChange.EnteredEditMode) Show();
        };
    }

    [MenuItem("Lazy River/New Preview")]
    public static void Show()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Clear();
        RiverGenerator river = Object.FindFirstObjectByType<RiverGenerator>();
        if (river != null) river.Preview();
    }

    // old previews stick around after scripts recompile, so find them by name
    static void Clear()
    {
        foreach (GameObject thing in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (thing != null && thing.name == "Built River" && !EditorUtility.IsPersistent(thing)) Object.DestroyImmediate(thing);
        }
    }
}
