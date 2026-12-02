using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Lazy River > Rebuild Scene
// remakes the scene from nothing. the river itself only gets built when you press play
public static class SceneBuilder
{
    [MenuItem("Lazy River/Rebuild Scene")]
    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // sunny afternoon
        Light sun = Object.FindFirstObjectByType<Light>();
        sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
        sun.color = new Color(1f, 0.95f, 0.85f);
        sun.shadows = LightShadows.Soft;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.75f, 0.88f, 0.95f);
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 120f;

        RiverGenerator river = new GameObject("River").AddComponent<RiverGenerator>();
        Camera.main.fieldOfView = 50f;
        Camera.main.gameObject.AddComponent<OverheadCamera>().river = river;

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/Scenes/LazyRiver.unity");
    }
}
