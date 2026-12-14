using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ElUltimoTurno.EditorTools
{
    /// <summary>
    /// Configurador del Nivel 1. Al importar el paquete por primera vez crea automáticamente la escena
    /// Assets/ElUltimoTurno/Scenes/EL_ULTIMO_TURNO_Nivel1.unity, sus materiales y la añade a Build Settings (posición 0).
    /// No modifica ni borra ninguna escena ni script existente del proyecto.
    /// </summary>
    [InitializeOnLoad]
    public static class ElUltimoTurnoSetup
    {
        const string Root = "Assets/ElUltimoTurno";
        const string ScenePath = Root + "/Scenes/EL_ULTIMO_TURNO_Nivel1.unity";
        const string Ch2ScenePath = Root + "/Scenes/EL_ULTIMO_TURNO_Capitulo2.unity";
        const string MatDir = Root + "/Materials";
        const string ResMatDir = Root + "/Resources/ElUltimoTurno/Materiales";
        const string TransparentPath = ResMatDir + "/EUT_Transparente.mat";

        static ElUltimoTurnoSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EnsureChapter2Assets();
            if (File.Exists(ScenePath)) { EnsureBuildSettings(); return; }
            if (SessionState.GetBool("eut_setup_attempted", false)) return;
            SessionState.SetBool("eut_setup_attempted", true);
            bool ok = EditorUtility.DisplayDialog("El Último Turno · Nivel 1",
                "Se va a crear la escena del Nivel 1 (EL_ULTIMO_TURNO_Nivel1) y se añadirá como primera escena en Build Settings.\n\n" +
                "No se modificará ninguna de tus escenas ni scripts existentes.",
                "Crear y abrir la escena", "Ahora no");
            if (ok) CreateScene();
        }

        [MenuItem("El Último Turno/Crear o reparar la escena del Nivel 1", false, 1)]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(MatDir);

            Material lit, emissive, particle;
            CreateMaterials(out lit, out emissive, out particle);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.032f, 0.035f, 0.045f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.014f, 0.017f, 0.024f);
            RenderSettings.fogDensity = 0.032f;
            RenderSettings.reflectionIntensity = 0.15f;

            var go = new GameObject("EL_ULTIMO_TURNO_Bootstrap");
            var b = go.AddComponent<Bootstrap>();
            b.litTemplate = lit;
            b.emissiveTemplate = emissive;
            b.particleTemplate = particle;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[El Último Turno] Escena creada: " + ScenePath + ". Pulsa Play para jugar el Nivel 1.");
        }

        [MenuItem("El Último Turno/Abrir la escena del Nivel 1", false, 2)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { CreateScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("El Último Turno/Borrar la partida guardada", false, 20)]
        public static void DeleteSave()
        {
            SaveSystem.Delete();
            Debug.Log("[El Último Turno] Partida guardada eliminada.");
        }

        [MenuItem("El Último Turno/Restablecer opciones (volumen, sensibilidad)", false, 21)]
        public static void ResetOptions()
        {
            Settings.ResetDefaults();
            Debug.Log("[El Último Turno] Opciones restablecidas.");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        static void CreateMaterials(out Material lit, out Material emissive, out Material particle)
        {
            Shader litShader = null;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var r = tmp.GetComponent<MeshRenderer>();
            if (r != null && r.sharedMaterial != null) litShader = r.sharedMaterial.shader;
            Object.DestroyImmediate(tmp);
            if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            lit = LoadOrCreate(MatDir + "/EUT_Lit.mat", litShader);
            emissive = LoadOrCreate(MatDir + "/EUT_Emisivo.mat", litShader);
            if (emissive.HasProperty("_EmissionColor"))
            {
                emissive.EnableKeyword("_EMISSION");
                emissive.SetColor("_EmissionColor", Color.white);
                emissive.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (emissive.HasProperty("_BaseMap")) emissive.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (emissive.HasProperty("_MainTex")) emissive.SetTexture("_MainTex", Texture2D.whiteTexture);
            EditorUtility.SetDirty(emissive);

            Shader ps = null;
            string[] names = { "Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit", "Legacy Shaders/Particles/Alpha Blended", "Sprites/Default" };
            bool urp = litShader != null && litShader.name.StartsWith("Universal");
            foreach (var n in names)
            {
                if (!urp && n.StartsWith("Universal")) continue;
                ps = Shader.Find(n);
                if (ps != null) break;
            }
            particle = ps != null ? LoadOrCreate(MatDir + "/EUT_Lluvia.mat", ps) : null;
            EnsureTransparent(litShader);
            if (particle != null)
            {
                var c = new Color(0.55f, 0.6f, 0.7f, 0.35f);
                if (particle.HasProperty("_BaseColor")) particle.SetColor("_BaseColor", c);
                if (particle.HasProperty("_Color")) particle.SetColor("_Color", c);
                EditorUtility.SetDirty(particle);
            }
            AssetDatabase.SaveAssets();
        }

        static Material LoadOrCreate(string path, Shader s)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) { if (s != null && m.shader != s) m.shader = s; return m; }
            m = new Material(s);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void EnsureBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool changed = false;
            int idx = list.FindIndex(s => s.path == ScenePath);
            if (!(idx == 0 && list[0].enabled))
            {
                if (idx >= 0) list.RemoveAt(idx);
                list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                changed = true;
            }
            if (File.Exists(Ch2ScenePath))
            {
                int i2 = list.FindIndex(s => s.path == Ch2ScenePath);
                if (i2 != 1 || !list[1].enabled)
                {
                    if (i2 >= 0) list.RemoveAt(i2);
                    list.Insert(Mathf.Min(1, list.Count), new EditorBuildSettingsScene(Ch2ScenePath, true));
                    changed = true;
                }
            }
            if (changed) EditorBuildSettings.scenes = list.ToArray();
        }

        // ================================================================ CAPÍTULO 2
        static Shader CurrentLitShader()
        {
            // sin tocar la escena abierta: el material por defecto del pipeline activo
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null && rp.defaultMaterial != null) return rp.defaultMaterial.shader;
            if (rp == null) { var std = Shader.Find("Standard"); if (std != null) return std; }
            Shader litShader = null;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var r = tmp.GetComponent<MeshRenderer>();
            if (r != null && r.sharedMaterial != null) litShader = r.sharedMaterial.shader;
            Object.DestroyImmediate(tmp);
            if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");
            return litShader;
        }

        /// <summary>
        /// Plantilla de material transparente (cristales de vigilancia y manchas). Vive en Resources para que su
        /// variante de shader se incluya siempre en la compilación, con URP o con el pipeline Built-in.
        /// </summary>
        static void EnsureTransparent(Shader litShader)
        {
            if (litShader == null) return;
            EnsureFolder(ResMatDir);
            var m = AssetDatabase.LoadAssetAtPath<Material>(TransparentPath);
            bool created = false;
            if (m == null) { m = new Material(litShader); AssetDatabase.CreateAsset(m, TransparentPath); created = true; }
            if (created || m.shader != litShader)
            {
                m.shader = litShader;
                MatLibCh2.MakeTransparent(m);
                MatLib.SetColor(m, new Color(1f, 1f, 1f, 0.5f));
                EditorUtility.SetDirty(m);
                AssetDatabase.SaveAssets();
            }
        }

        static void EnsureChapter2Assets()
        {
            try
            {
                EnsureTransparent(CurrentLitShader());
                if (File.Exists(ScenePath)) EnsureBuildSettings();
            }
            catch (System.Exception e) { Debug.LogWarning("[El Último Turno] Configuración del Capítulo 2: " + e.Message); }
        }

        [MenuItem("El Último Turno/Capítulo 2/Crear o reparar la escena del Capítulo 2", false, 40)]
        public static void CreateChapter2Scene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(MatDir);
            Material lit, emissive, particle;
            CreateMaterials(out lit, out emissive, out particle);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.032f, 0.035f, 0.045f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.014f, 0.017f, 0.024f);
            RenderSettings.fogDensity = 0.032f;
            RenderSettings.reflectionIntensity = 0.15f;
            var go = new GameObject("EL_ULTIMO_TURNO_Bootstrap_Capitulo2");
            var b = go.AddComponent<Bootstrap>();
            b.litTemplate = lit;
            b.emissiveTemplate = emissive;
            b.particleTemplate = particle;
            b.capituloInicial = 2;
            EditorSceneManager.SaveScene(scene, Ch2ScenePath);
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[El Último Turno] Escena del Capítulo 2 creada: " + Ch2ScenePath);
        }

        [MenuItem("El Último Turno/Capítulo 2/Abrir la escena del Capítulo 2", false, 41)]
        public static void OpenChapter2Scene()
        {
            if (!File.Exists(Ch2ScenePath)) { CreateChapter2Scene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Ch2ScenePath);
        }

        [MenuItem("El Último Turno/Capítulo 2/Jugar el Capítulo 2 (Play)", false, 42)]
        public static void PlayChapter2()
        {
            OpenChapter2Scene();
            if (File.Exists(Ch2ScenePath)) EditorApplication.EnterPlaymode();
        }

        [MenuItem("El Último Turno/Capítulo 2/Borrar la partida guardada del Capítulo 2", false, 60)]
        public static void DeleteSave2()
        {
            SaveSystem.Delete(2);
            Debug.Log("[El Último Turno] Partida del Capítulo 2 eliminada.");
        }

        [MenuItem("El Último Turno/Borrar todo el progreso (capítulos y campaña)", false, 22)]
        public static void DeleteAll()
        {
            if (!EditorUtility.DisplayDialog("El Último Turno", "Se borrarán las partidas de los capítulos 1 y 2 y las evidencias conservadas del Capítulo 1.", "Borrar", "Cancelar")) return;
            SaveSystem.Delete(1);
            SaveSystem.Delete(2);
            Campaign.Delete();
            Debug.Log("[El Último Turno] Todo el progreso eliminado.");
        }
    }
}
