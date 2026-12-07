// SALTWIND HARBOR - editor helpers.  Menu: Tools > Saltwind Harbor
// 1) sets the shared palette material up for your render pipeline (URP / Built-in / HDRP fallback)
// 2) builds one prefab per model: shared material, simple colliders, static flags (LOD groups come from the FBX)
// 3) builds the demo harbour scene (same layout as the Blender hero renders)
// Editor-only; nothing here ships in a player build.
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SaltwindHarbor.EditorTools
{
    /// <summary>Import settings for every model inside Assets/SaltwindHarbor/Models.</summary>
    public class SaltwindImportSettings : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').Contains("SaltwindHarbor/Models/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;   // one shared material is assigned by the prefab builder
            mi.importNormals = ModelImporterNormals.Import;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.isReadable = false;
        }
    }

    /// <summary>First import: creates the palette material for the active pipeline automatically (once).</summary>
    [InitializeOnLoad]
    public static class SaltwindFirstRun
    {
        static SaltwindFirstRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(SaltwindTools.Root + "/Textures/Saltwind_Palette.png") == null) return;
                if (AssetDatabase.LoadAssetAtPath<Material>(SaltwindTools.Root + "/Materials/Saltwind_Palette.mat") != null) return;
                SaltwindTools.FixMaterial();
            };
        }
    }

    public static class SaltwindTools
    {
        public const string Root = "Assets/SaltwindHarbor";
        const string MatPath = Root + "/Materials/Saltwind_Palette.mat";
        const string WaterMatPath = Root + "/Materials/Saltwind_DemoWater.mat";
        const string PrefabDir = Root + "/Prefabs";

        static Shader LitShader()
        {
            Shader sh = null;
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null)
            {
                string n = rp.GetType().Name;
                if (n.Contains("HD")) sh = Shader.Find("HDRP/Lit");
                if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (sh == null) sh = Shader.Find("Standard");
            return sh;
        }

        static void SetupMaterial(Material mat, Texture2D baseTex, Texture2D emiTex, float smooth)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseTex);
            if (mat.HasProperty("_BaseColorMap")) mat.SetTexture("_BaseColorMap", baseTex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", baseTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smooth);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (emiTex != null)
            {
                if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", emiTex);
                if (mat.HasProperty("_EmissiveColorMap")) mat.SetTexture("_EmissiveColorMap", emiTex);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(1.6f, 1.6f, 1.6f, 1f));
                if (mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor", new Color(1.6f, 1.6f, 1.6f, 1f));
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
        }

        [MenuItem("Tools/Saltwind Harbor/1. Fix Material For Current Pipeline", false, 1)]
        public static void FixMaterial()
        {
            var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Saltwind_Palette.png");
            var emiTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Saltwind_Emission.png");
            if (baseTex == null) { Debug.LogError("[Saltwind] Palette texture missing under " + Root + "/Textures"); return; }
            var sh = LitShader();
            if (sh == null) { Debug.LogError("[Saltwind] No Lit/Standard shader found."); return; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                if (!AssetDatabase.IsValidFolder(Root + "/Materials")) AssetDatabase.CreateFolder(Root, "Materials");
                mat = new Material(sh); AssetDatabase.CreateAsset(mat, MatPath);
            }
            mat.shader = sh;
            SetupMaterial(mat, baseTex, emiTex, 0.15f);
            EditorUtility.SetDirty(mat);

            var water = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
            if (water == null) { water = new Material(sh); AssetDatabase.CreateAsset(water, WaterMatPath); }
            water.shader = sh;
            var deep = new Color(0.10f, 0.38f, 0.45f, 1f);
            if (water.HasProperty("_BaseColor")) water.SetColor("_BaseColor", deep);
            if (water.HasProperty("_Color")) water.SetColor("_Color", deep);
            if (water.HasProperty("_Smoothness")) water.SetFloat("_Smoothness", 0.93f);
            if (water.HasProperty("_Glossiness")) water.SetFloat("_Glossiness", 0.93f);
            EditorUtility.SetDirty(water);
            AssetDatabase.SaveAssets();
            Debug.Log("[Saltwind] Materials set to " + sh.name);
        }

        static bool IsDynamic(string n) { return n.Contains("_Boat_") || n.Contains("Seagull") || n.Contains("_Prop_Fish") || n.Contains("_Boat_Oars"); }

        [MenuItem("Tools/Saltwind Harbor/2. Build Prefabs", false, 2)]
        public static void BuildPrefabs()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null) { FixMaterial(); mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath); }
            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder(Root, "Prefabs");
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { Root + "/Models" });
            int count = 0;
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.name = model.name;
                bool tile = model.name.Contains("_Tile_") && !model.name.Contains("Water");
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    var child = t.gameObject;
                    if (child.name.EndsWith("_COL"))
                    {
                        // simple convex collision mesh exported next to the visual mesh
                        var mf = child.GetComponent<MeshFilter>();
                        var mc = child.AddComponent<MeshCollider>();
                        if (mf != null) { mc.sharedMesh = mf.sharedMesh; mc.convex = true; }
                        var mr = child.GetComponent<MeshRenderer>();
                        if (mr != null) Object.DestroyImmediate(mr);
                        if (mf != null) Object.DestroyImmediate(mf);
                        continue;
                    }
                    var rend = child.GetComponent<MeshRenderer>();
                    if (rend != null && mat != null) rend.sharedMaterial = mat;
                    if (tile && rend != null && !child.name.EndsWith("_LOD1"))
                    {
                        var mf = child.GetComponent<MeshFilter>();
                        var mc = child.AddComponent<MeshCollider>();     // terrain tiles: exact (non-convex) collider
                        if (mf != null) mc.sharedMesh = mf.sharedMesh;
                    }
                }
                if (!IsDynamic(model.name))
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                        GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + model.name + ".prefab");
                Object.DestroyImmediate(go);
                count++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Saltwind] Built " + count + " prefabs in " + PrefabDir);
        }

        // Blender (x, y, z; Z up) -> Unity (-x, z, -y; Y up). Blender yaw (deg, about Z) -> Unity yaw = -yaw.
        static Vector3 B2U(float x, float y, float z) { return new Vector3(-x, z, -y); }

        static int missing;
        static void Place(string name, float x, float y, float z, float yaw, float scale, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + name + ".prefab");
            if (prefab == null) { missing++; return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = B2U(x, y, z);
            go.transform.localRotation = Quaternion.Euler(0f, -yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
        }

        [MenuItem("Tools/Saltwind Harbor/3. Create Demo Scene", false, 3)]
        public static void CreateDemoScene()
        {
            if (AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir }).Length == 0) { FixMaterial(); BuildPrefabs(); }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var root = new GameObject("Saltwind Harbor Demo").transform;
            missing = 0;
            var L = SaltwindDemoLayout.Harbour;
            for (int i = 0; i < L.Length; i++)
                Place(L[i].id, L[i].x, L[i].y, L[i].z, L[i].yaw, L[i].scale, root);

            // demo water plane at the kit's water level (y = -0.6)
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Demo Water (replace with your water shader)";
            water.transform.position = new Vector3(0f, -0.6f, -20f);
            water.transform.localScale = new Vector3(40f, 1f, 40f);
            var wm = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
            if (wm != null) water.GetComponent<MeshRenderer>().sharedMaterial = wm;

            // low warm evening sun from the west, soft sky ambient, light haze
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.LookRotation(-new Vector3(0.913f, 0.25f, -0.369f).normalized);
                sun.color = new Color(1f, 0.82f, 0.62f);
                sun.intensity = 1.5f;
                sun.shadows = LightShadows.Soft;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.78f, 0.74f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.36f, 0.34f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.82f, 0.84f, 0.84f);
            RenderSettings.fogDensity = 0.006f;

            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = B2U(2f, 30f, 6.8f);                  // same view as the hero render
                cam.transform.LookAt(B2U(-8f, -5f, 2.2f));
                cam.fieldOfView = 38f;
                cam.farClipPlane = 1000f;
            }
            if (!AssetDatabase.IsValidFolder(Root + "/Scenes")) AssetDatabase.CreateFolder(Root, "Scenes");
            EditorSceneManager.SaveScene(scene, Root + "/Scenes/Saltwind_Demo.unity");
            if (missing > 0) Debug.LogWarning("[Saltwind] " + missing + " placements skipped (prefab not found).");
            Debug.Log("[Saltwind] Demo scene saved to " + Root + "/Scenes/Saltwind_Demo.unity");
        }
    }
}
#endif
