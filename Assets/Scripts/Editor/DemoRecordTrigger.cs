using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace ButterflyGarden.EditorTools
{
    /// <summary>
    /// Starts a showcase recording when the file "Temp/bg_record_request" appears (or from the menu):
    /// flags the run for DemoRecorder and enters play mode in the game scene.
    /// </summary>
    [InitializeOnLoad]
    static class DemoRecordTrigger
    {
        const string Request = "Temp/bg_record_request";
        static double _next;

        static DemoRecordTrigger() { EditorApplication.update += Poll; }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            File.Delete(Request);
            Start();
        }

        [MenuItem("Butterfly Garden/Record Showcase Video Frames")]
        static void Start()
        {
            if (EditorSceneManager.GetActiveScene().path != "Assets/Scenes/SampleScene.unity")
                EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/bg_record_active", "1");
            EditorApplication.isPlaying = true;
        }
    }
}
