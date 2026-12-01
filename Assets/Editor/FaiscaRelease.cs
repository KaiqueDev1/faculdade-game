#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Faisca.EditorTools
{
    /// <summary>
    /// Ferramentas de entrega: prints das fases (Docs/Prints) e executável do Windows (Build/Windows).
    /// </summary>
    public static class FaiscaRelease
    {
        private const string PrintDir = "Docs/Prints";
        private const string BuildPath = "Build/Windows/Faisca.exe";

        [MenuItem("Faísca/Tirar prints das fases", priority = 20)]
        public static void TakePrints()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(PrintDir);
            int count = 0;

            try
            {
                count += PrintScene("MainMenu", "00_menu", null);
                for (int i = 1; i <= 4; i++)
                {
                    EditorUtility.DisplayProgressBar("Faísca", $"Prints da Fase {i}...", i / 5f);
                    count += PrintScene($"Fase{i}", $"fase{i}", new[] { 0f, 0.33f, 0.66f, 1f });
                }
                count += PrintScene("GameOver", "05_game_over", null);
                count += PrintScene("Vitoria", "06_vitoria", null);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            }

            Debug.Log($"[Faísca] {count} prints salvos em {Path.GetFullPath(PrintDir)}");
        }

        /// <summary>Abre a cena (sem salvar mudanças) e renderiza a câmera com o HUD em 1920x1080.</summary>
        private static int PrintScene(string scene, string fileName, float[] positions)
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity", OpenSceneMode.Single);
            var cam = Object.FindAnyObjectByType<Camera>();
            if (cam == null) return 0;

            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
            }

            if (positions == null)
            {
                Render(cam, $"{PrintDir}/{fileName}.png");
                return 1;
            }

            var follow = cam.GetComponent<CameraFollow>();
            var so = follow != null ? new SerializedObject(follow) : null;
            float minX = so != null ? so.FindProperty("minBounds").vector2Value.x : 0f;
            float maxX = so != null ? so.FindProperty("maxBounds").vector2Value.x : 40f;

            int n = 0;
            foreach (float t in positions)
            {
                cam.transform.position = new Vector3(Mathf.Lerp(minX, maxX, t), 3.5f, -10f);
                // o nome da fase só aparece no primeiro print
                var title = GameObject.Find("NomeDaFase");
                if (title != null) title.SetActive(n == 0);
                Render(cam, $"{PrintDir}/{fileName}_{n + 1}.png");
                n++;
            }
            return n;
        }

        private static void Render(Camera cam, string path)
        {
            const int w = 1920, h = 1080;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var oldTarget = cam.targetTexture;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            cam.targetTexture = oldTarget;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }

        [MenuItem("Faísca/Gerar executável (Windows)", priority = 21)]
        public static void BuildWindows()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            PlayerSettings.productName = "Faísca - A Última Brasa";
            PlayerSettings.companyName = "Kaique";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = BuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Faísca] Executável pronto: {Path.GetFullPath(BuildPath)} ({summary.totalSize / (1024 * 1024)} MB)");
                EditorUtility.RevealInFinder(Path.GetFullPath(BuildPath));
            }
            else
            {
                Debug.LogError($"[Faísca] O build falhou: {summary.result}, {summary.totalErrors} erro(s). Veja o Console.");
            }
        }
    }
}
#endif
