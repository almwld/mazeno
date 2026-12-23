#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;

namespace LuminaryMaze.EditorTools
{
    [InitializeOnLoad]
    public static class LuminaryMazeProjectBootstrap
    {
        const string ScenePath = "Assets/LuminaryMaze/Scenes/Main.unity";
        static LuminaryMazeProjectBootstrap()
        {
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool("LuminaryMazeBootstrapDone", false)) return;
                if (File.Exists(ScenePath))
                {
                    string existingScene = File.ReadAllText(ScenePath);
                    bool hasCurrentScreens = existingScene.Contains("TitleScreen") &&
                        existingScene.Contains("ResultsScreen");
                    if (hasCurrentScreens)
                    {
                        SessionState.SetBool("LuminaryMazeBootstrapDone", true);
                        return;
                    }
                    Debug.LogWarning("Luminary Maze scene is missing the current title/results UI. Rebuilding the generated scene.");
                    ImportAndAssemble();
                    SessionState.SetBool("LuminaryMazeBootstrapDone", true);
                    return;
                }
                bool vegetationReady = Directory.Exists("ThirdParty/SourceRepositories/ProblematicToucan__stylized-vegetation/Stylized Vegetation/Assets");
                bool openKitReady = Directory.Exists("ThirdParty/SourceRepositories/GrokCodeReliant__OpenKit3D/Assets");
                if (!vegetationReady && !openKitReady)
                    Debug.LogWarning("Luminary Maze source art is not initialized. Building the playable scene with built-in fallback geometry.");
                ImportAndAssemble();
                SessionState.SetBool("LuminaryMazeBootstrapDone", true);
            };
        }

        // Unity Build Automation invokes this after script compilation and before player export.
        // The scene is generated at build time because generated Unity scene assets are not committed.
        public static void CloudBuildPreExport()
        {
            ImportAndAssemble();

            const string scenePath = "Assets/LuminaryMaze/Scenes/Main.unity";
            if (!File.Exists(scenePath))
                throw new System.InvalidOperationException("Luminary Maze scene generation did not create " + scenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
            AssetDatabase.SaveAssets();

            if (EditorBuildSettings.scenes.Length == 0 ||
                !EditorBuildSettings.scenes[0].enabled ||
                EditorBuildSettings.scenes[0].path != scenePath)
                throw new System.InvalidOperationException("Luminary Maze Main scene is not enabled in Build Settings.");

            var hud = GameObject.Find("HUD") ? GameObject.Find("HUD").GetComponent<HudPresenter>() : null;
            if (hud == null || hud.startButton == null || hud.menuRoot == null ||
                hud.retryButton == null || hud.menuButton == null || hud.resultRoot == null)
                throw new System.InvalidOperationException(
                    "Luminary Maze startup UI validation failed: HUD, title Start button, or results controls are missing.");

            Debug.Log("Luminary Maze Cloud Build pre-export: generated and validated the title screen, " +
                "start button, results controls, and enabled " + scenePath);
        }

        [MenuItem("Luminary Maze/Import art and assemble playable scene")]
        public static void ImportAndAssemble()
        {
            EnsureUrpAsset();
            ConfigurePlayerSettings();
            Directory.CreateDirectory("Assets/LuminaryMaze/Art/Imported");
            CopySource("ThirdParty/SourceRepositories/ProblematicToucan__stylized-vegetation/Stylized Vegetation/Assets/GarammStudio/Stylized",
                "Assets/LuminaryMaze/Art/Imported/StylizedVegetation");
            CopySource("ThirdParty/SourceRepositories/GrokCodeReliant__OpenKit3D/Assets/Art/Forest",
                "Assets/LuminaryMaze/Art/Imported/OpenKit/Forest");
            CopySource("ThirdParty/SourceRepositories/GrokCodeReliant__OpenKit3D/Assets/OpenKit3D",
                "Assets/LuminaryMaze/Art/Imported/OpenKit");
            CopySource("ThirdParty/SourceRepositories/GrokCodeReliant__OpenKit3D/Assets/HeroRig",
                "Assets/LuminaryMaze/Art/Imported/HeroRig");
            PatchHeroShaderCompatibility();
            PatchHeroApiCompatibility();
            CopySource("ThirdParty/SourceRepositories/GrokCodeReliant__OpenKit3D/LICENSE",
                "Assets/LuminaryMaze/Art/Imported/OpenKit/LICENSE");
            CopySource("ThirdParty/SourceRepositories/ProblematicToucan__stylized-vegetation/LICENSE",
                "Assets/LuminaryMaze/Art/Imported/StylizedVegetation/LICENSE");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssembleScene();
        }

        static void CopySource(string source, string destination)
        {
            if (!File.Exists(source) && !Directory.Exists(source)) return;
            if (Directory.Exists(source))
            {
                if (Directory.Exists(destination)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                FileUtil.CopyFileOrDirectory(source, destination);
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                if (!File.Exists(destination)) File.Copy(source, destination);
            }
        }

        static void PatchHeroApiCompatibility()
        {
            const string weaponPath = "Assets/LuminaryMaze/Art/Imported/HeroRig/Scripts/Runtime/HeroWeaponController.cs";
            if (!File.Exists(weaponPath))
                throw new System.InvalidOperationException("HeroRig weapon controller was not imported: " + weaponPath);

            string source = File.ReadAllText(weaponPath);
            string patched = source
                .Replace("readonly HashSet<int> _hitOnce = new HashSet<int>();",
                         "readonly HashSet<UnityEngine.EntityId> _hitOnce = new HashSet<UnityEngine.EntityId>();")
                .Replace("col.transform.root.GetInstanceID()", "col.transform.root.GetEntityId()")
                .Replace("int id = col.transform.root.GetEntityId();",
                         "UnityEngine.EntityId id = col.transform.root.GetEntityId();")
                .Replace("EntityId id = col.transform.root.GetEntityId();",
                         "UnityEngine.EntityId id = col.transform.root.GetEntityId();")
                // Collapse any number of repeated qualifiers left by earlier cloud-build workspaces.
                .Replace("UnityEngine.UnityEngine.EntityId", "UnityEngine.EntityId");
            patched = System.Text.RegularExpressions.Regex.Replace(
                patched,
                @"(?:UnityEngine\.){2,}EntityId",
                "UnityEngine.EntityId");

            if (patched.Contains("GetInstanceID()") ||
                patched.Contains("HashSet<int> _hitOnce") ||
                patched.Contains("int id = col.transform.root.GetEntityId();") ||
                patched.Contains("UnityEngine.UnityEngine.EntityId") ||
                !patched.Contains("readonly HashSet<UnityEngine.EntityId> _hitOnce = new HashSet<UnityEngine.EntityId>();") ||
                !patched.Contains("UnityEngine.EntityId id = col.transform.root.GetEntityId();"))
                throw new System.InvalidOperationException("HeroRig API migration did not fully apply before asset import.");

            if (patched != source)
            {
                File.WriteAllText(weaponPath, patched);
                Debug.Log("Luminary Maze: migrated HeroRig weapon hit tracking to Unity EntityId.");
            }
        }

        static void PatchHeroShaderCompatibility()
        {
            const string shaderPath = "Assets/LuminaryMaze/Art/Imported/HeroRig/Shaders/HeroFlatVertexColor.shader";
            if (!File.Exists(shaderPath)) return;

            string shader = File.ReadAllText(shaderPath);
            shader = shader.Replace("HsvToRgb", "LuminaryHero_HsvToRgb");
            shader = shader.Replace("RgbToHsv", "LuminaryHero_RgbToHsv");
            File.WriteAllText(shaderPath, shader);
        }

        static GameObject FindPrefab(string query)
        {
            var ids = AssetDatabase.FindAssets(query + " t:Prefab", new[] { "Assets/LuminaryMaze/Art/Imported" });
            foreach (var id in ids)
            {
                var path = AssetDatabase.GUIDToAssetPath(id);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab) return prefab;
            }
            return null;
        }

        static void ConfigurePlayerSettings()
        {
            PlayerSettings.productName = "Luminary Maze";
            PlayerSettings.companyName = "almwld";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.almwld.luminarymaze");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        }

        static void EnsureUrpAsset()
        {
            Directory.CreateDirectory("Assets/LuminaryMaze/Settings");
            const string rendererPath = "Assets/LuminaryMaze/Settings/LuminaryRenderer.asset";
            const string pipelinePath = "Assets/LuminaryMaze/Settings/LuminaryURP.asset";
            var pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (!pipeline)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (!renderer)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                }
                pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
                if (!pipeline)
                {
                    pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
                    AssetDatabase.CreateAsset(pipeline, pipelinePath);
                }
                var setup = new SerializedObject(pipeline);
                var renderers = setup.FindProperty("m_RendererDataList");
                if (renderers != null)
                {
                    renderers.arraySize = 1;
                    renderers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                }
                var defaultIndex = setup.FindProperty("m_DefaultRendererIndex");
                if (defaultIndex != null) defaultIndex.intValue = 0;
                setup.ApplyModifiedPropertiesWithoutUndo();
            }

            // Never rewrite a pipeline asset owned by the host project. Tune a project-local copy.
            string pipelineAssetPath = AssetDatabase.GetAssetPath(pipeline);
            if (!string.IsNullOrEmpty(pipelineAssetPath) && pipelineAssetPath != pipelinePath)
            {
                var ownedPipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
                if (ownedPipeline)
                {
                    pipeline = ownedPipeline;
                }
                else
                {
                    pipeline = Object.Instantiate(pipeline);
                    pipeline.name = "LuminaryURP";
                    AssetDatabase.CreateAsset(pipeline, pipelinePath);
                }
            }

            // A restrained URP profile keeps the lantern and guardian readable on mobile GPUs.
            var serialized = new SerializedObject(pipeline);
            var scale = serialized.FindProperty("m_RenderScale");
            if (scale != null) scale.floatValue = .75f;
            var hdr = serialized.FindProperty("m_SupportsHDR");
            if (hdr != null) hdr.boolValue = false;
            var shadowDistance = serialized.FindProperty("m_ShadowDistance");
            if (shadowDistance != null) shadowDistance.floatValue = 12f;
            var softShadows = serialized.FindProperty("m_SoftShadowsSupported");
            if (softShadows != null) softShadows.boolValue = false;
            var additionalShadows = serialized.FindProperty("m_AdditionalLightShadowsSupported");
            if (additionalShadows != null) additionalShadows.boolValue = false;
            var additionalLimit = serialized.FindProperty("m_AdditionalLightsPerObjectLimit");
            if (additionalLimit != null) additionalLimit.intValue = 2;
            var msaa = serialized.FindProperty("m_MSAA");
            if (msaa != null) msaa.intValue = 2;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            AssetDatabase.SaveAssets();
        }

        static Material MakeMaterial(string name, Color color, float emission = 0f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (GraphicsSettings.currentRenderPipeline == null)
                shader = Shader.Find("Standard");
            var material = new Material(shader) { name = name, color = color };
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            var path = "Assets/LuminaryMaze/Materials/" + name + ".mat";
            Directory.CreateDirectory("Assets/LuminaryMaze/Materials");
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static GameObject CreatePrimitivePrefab(string name, PrimitiveType type, Vector3 scale, Material material, string folder)
        {
            Directory.CreateDirectory(folder);
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (renderer && material) renderer.sharedMaterial = material;
            if (name == "FloorTile")
            {
                var box = go.GetComponent<BoxCollider>();
                if (box) Object.DestroyImmediate(box);
            }
            if (name == "AetherGem")
            {
                var sphere = go.GetComponent<SphereCollider>();
                if (sphere) sphere.isTrigger = true;
                go.AddComponent<GemPickup>();
            }
            var path = folder + "/" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject BuildTreeWallPrefab(GameObject source, string prefabName)
        {
            var wrapper = new GameObject(prefabName);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(source);
            visual.name = "FoliageVisual";
            visual.transform.SetParent(wrapper.transform, false);
            visual.transform.localScale = Vector3.one * 1.65f;
            foreach (var visualCollider in visual.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(visualCollider);
            var collider = wrapper.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 1.35f, 0f);
            collider.size = new Vector3(4f, 2.7f, 1.45f);
            var path = "Assets/LuminaryMaze/Prefabs/Generated/" + prefabName + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(wrapper, path);
            Object.DestroyImmediate(wrapper);
            return prefab;
        }


        static Transform CreateFallbackPart(string name, PrimitiveType type, Transform parent,
            Vector3 position, Vector3 scale, Material material, Vector3 rotation = default)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(rotation);
            part.transform.localScale = scale;
            var collider = part.GetComponent<Collider>();
            if (collider) Object.DestroyImmediate(collider);
            var renderer = part.GetComponent<Renderer>();
            if (renderer && material) renderer.sharedMaterial = material;
            return part.transform;
        }

        static ProceduralCharacterAnimator BuildFallbackCharacter(GameObject owner, bool guardian,
            Material bodyMaterial, Material accentMaterial, Material eyeMaterial)
        {
            var visual = new GameObject(guardian ? "GuardianRig" : "RunnerRig");
            visual.transform.SetParent(owner.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            var torso = CreateFallbackPart("Torso", PrimitiveType.Capsule, visual.transform,
                new Vector3(0f, .98f, 0f), guardian ? new Vector3(.82f, .9f, .62f) : new Vector3(.48f, .68f, .34f), bodyMaterial);
            var head = CreateFallbackPart("Head", PrimitiveType.Sphere, visual.transform,
                new Vector3(0f, guardian ? 1.72f : 1.62f, .02f), guardian ? new Vector3(.58f, .58f, .55f) : new Vector3(.36f, .36f, .34f), accentMaterial);
            var leftArm = CreateFallbackPart("LeftArm", PrimitiveType.Capsule, visual.transform,
                new Vector3(guardian ? -.48f : -.34f, 1.02f, 0f), guardian ? new Vector3(.25f, .76f, .25f) : new Vector3(.17f, .58f, .17f), bodyMaterial, new Vector3(0f, 0f, -8f));
            var rightArm = CreateFallbackPart("RightArm", PrimitiveType.Capsule, visual.transform,
                new Vector3(guardian ? .48f : .34f, 1.02f, 0f), guardian ? new Vector3(.25f, .76f, .25f) : new Vector3(.17f, .58f, .17f), bodyMaterial, new Vector3(0f, 0f, 8f));
            var leftLeg = CreateFallbackPart("LeftLeg", PrimitiveType.Capsule, visual.transform,
                new Vector3(-.16f, .36f, 0f), guardian ? new Vector3(.3f, .78f, .32f) : new Vector3(.19f, .58f, .2f), accentMaterial);
            var rightLeg = CreateFallbackPart("RightLeg", PrimitiveType.Capsule, visual.transform,
                new Vector3(.16f, .36f, 0f), guardian ? new Vector3(.3f, .78f, .32f) : new Vector3(.19f, .58f, .2f), accentMaterial);
            if (guardian)
            {
                CreateFallbackPart("LeftEye", PrimitiveType.Sphere, visual.transform,
                    new Vector3(-.12f, 1.76f, .27f), Vector3.one * .085f, eyeMaterial);
                CreateFallbackPart("RightEye", PrimitiveType.Sphere, visual.transform,
                    new Vector3(.12f, 1.76f, .27f), Vector3.one * .085f, eyeMaterial);
                CreateFallbackPart("ChestCore", PrimitiveType.Sphere, visual.transform,
                    new Vector3(0f, 1.08f, .29f), Vector3.one * .2f, eyeMaterial);
            }
            var animator = owner.AddComponent<ProceduralCharacterAnimator>();
            animator.root = visual.transform;
            animator.torso = torso;
            animator.head = head;
            animator.leftArm = leftArm;
            animator.rightArm = rightArm;
            animator.leftLeg = leftLeg;
            animator.rightLeg = rightLeg;
            animator.Initialize();
            return animator;
        }

        static AudioClip CreateGemPickupClip()
        {
            const int rate = 22050;
            const int count = 5512;
            var clip = AudioClip.Create("AetherGemPickup", count, 1, rate, false);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float envelope = Mathf.Clamp01(t / .012f) * Mathf.Exp(-t * 13f);
                float tone = Mathf.Sin(2f * Mathf.PI * 880f * t) * .62f +
                    Mathf.Sin(2f * Mathf.PI * 1320f * t) * .38f;
                samples[i] = tone * envelope * .22f;
            }
            clip.SetData(samples, 0);
            Directory.CreateDirectory("Assets/LuminaryMaze/Settings");
            var path = "Assets/LuminaryMaze/Settings/AetherGemPickup.asset";
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static AudioClip CreateWarningClip()
        {
            const int rate = 22050;
            const int count = 11025;
            var clip = AudioClip.Create("GuardianWarningPulse", count, 1, rate, false);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float pulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .08f)) *
                    Mathf.Sin(2f * Mathf.PI * 740f * t);
                samples[i] = pulse * .22f;
            }
            clip.SetData(samples, 0);
            var path = "Assets/LuminaryMaze/Settings/GuardianWarningPulse.asset";
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static void RemoveMissingScriptsInHierarchy(GameObject root)
        {
            if (!root) return;
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
                if (removed > 0)
                    Debug.LogWarning("Luminary Maze: removed " + removed +
                        " missing script component(s) from imported object " + child.name + ".");
            }
        }

        static void AssembleScene()
        {
            Directory.CreateDirectory("Assets/LuminaryMaze/Scenes");
            Directory.CreateDirectory("Assets/LuminaryMaze/Prefabs/Generated");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var groundMat = MakeMaterial("TwilightGround", new Color(.12f, .19f, .18f));
            var grassMat = MakeMaterial("MazeGrass", new Color(.16f, .42f, .19f), .04f);
            var fallbackFoliageMat = MakeMaterial("FallbackFoliage", new Color(.08f, .3f, .2f));
            var fallbackTree = CreatePrimitivePrefab("FallbackTreeVisual", PrimitiveType.Capsule,
                new Vector3(.8f, 1.2f, .8f), fallbackFoliageMat, "Assets/LuminaryMaze/Prefabs/Generated");
            var gemMat = MakeMaterial("AetherGem_Cyan", new Color(.05f, .9f, 1f), 2.5f);
            var runnerMat = MakeMaterial("Runner_Mooncloth", new Color(.12f, .38f, .62f), .18f);
            var runnerAccentMat = MakeMaterial("Runner_SilverTrim", new Color(.62f, .82f, .95f), .35f);
            var guardianMat = MakeMaterial("Guardian_Obsidian", new Color(.12f, .16f, .25f), .45f);
            var guardianEyeMat = MakeMaterial("Guardian_CrimsonCore", new Color(1f, .035f, .12f), 3f);
            var portalMat = MakeMaterial("ExitPortal_Violet", new Color(.55f, .18f, 1f), 2f);
            var floor = CreatePrimitivePrefab("FloorTile", PrimitiveType.Cube, new Vector3(4f, .22f, 4f), groundMat, "Assets/LuminaryMaze/Prefabs/Generated");
            var gem = CreatePrimitivePrefab("AetherGem", PrimitiveType.Sphere, new Vector3(.42f, .62f, .42f), gemMat, "Assets/LuminaryMaze/Prefabs/Generated");
            var gemPickup = gem.GetComponent<GemPickup>();
            if (gemPickup)
            {
                gemPickup.pickupSound = CreateGemPickupClip();
                PrefabUtility.SavePrefabAsset(gem);
            }
            var gate = new GameObject("ExitGate");
            var left = GameObject.CreatePrimitive(PrimitiveType.Cube); left.name = "LeftPillar"; left.transform.SetParent(gate.transform); left.transform.localPosition = new Vector3(-.85f, 1.25f, 0); left.transform.localScale = new Vector3(.35f, 2.5f, .45f); left.GetComponent<Renderer>().sharedMaterial = portalMat;
            var right = GameObject.CreatePrimitive(PrimitiveType.Cube); right.name = "RightPillar"; right.transform.SetParent(gate.transform); right.transform.localPosition = new Vector3(.85f, 1.25f, 0); right.transform.localScale = new Vector3(.35f, 2.5f, .45f); right.GetComponent<Renderer>().sharedMaterial = portalMat;
            var top = GameObject.CreatePrimitive(PrimitiveType.Cube); top.name = "Arch"; top.transform.SetParent(gate.transform); top.transform.localPosition = new Vector3(0, 2.5f, 0); top.transform.localScale = new Vector3(2.05f, .35f, .45f); top.GetComponent<Renderer>().sharedMaterial = portalMat;
            var trigger = gate.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.center = new Vector3(0, 1.2f, 0); trigger.size = new Vector3(2.2f, 2.5f, 1.2f);
            gate.AddComponent<ExitGate>();
            var gatePrefab = PrefabUtility.SaveAsPrefabAsset(gate, "Assets/LuminaryMaze/Prefabs/Generated/ExitGate.prefab");
            Object.DestroyImmediate(gate);

            var start = new GameObject("StartLantern");
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere); orb.transform.SetParent(start.transform); orb.transform.localScale = Vector3.one * .25f; orb.GetComponent<Renderer>().sharedMaterial = gemMat;
            var lanternLight = start.AddComponent<Light>(); lanternLight.type = LightType.Point; lanternLight.color = new Color(1f,.55f,.2f); lanternLight.range = 5f; lanternLight.intensity = 2f;
            var startPrefab = PrefabUtility.SaveAsPrefabAsset(start, "Assets/LuminaryMaze/Prefabs/Generated/StartLantern.prefab");
            Object.DestroyImmediate(start);

            var tree = FindPrefab("stylized_bush_LOD");
            if (!tree) tree = FindPrefab("tree-pine-a");
            if (!tree) tree = FindPrefab("tree-broadleaf-a");
            if (!tree) tree = fallbackTree;
            var wall = BuildTreeWallPrefab(tree, "TreeWall_Bush");
            var treeSource = FindPrefab("stylized_tree_LOD");
            if (!treeSource) treeSource = FindPrefab("tree-pine-a");
            if (!treeSource) treeSource = fallbackTree ? fallbackTree : tree;
            var treeWall = BuildTreeWallPrefab(treeSource, "TreeWall_Tree");
            var hero = FindPrefab("Hero_Male");
            if (!hero) hero = FindPrefab("Barbarian");
            var monster = FindPrefab("monster-golem-stone");
            if (!monster) monster = FindPrefab("monster-skeleton-warrior");

            var root = new GameObject("MazeRoot");
            var maze = root.AddComponent<MazeGenerator>();
            maze.width = 21; maze.height = 21; maze.cellSize = 4f; maze.gemCount = 18; maze.mazeRoot = root.transform;
            maze.floorPrefab = floor; maze.wallPrefab = wall; maze.treeWallPrefab = wall;
            maze.grassMaterial = grassMat; maze.grassTuftsPerCell = 1; maze.grassBladeHeight = .32f;
            maze.wallVariants = new[] { wall, treeWall }; maze.gemPrefab = gem;
            maze.exitPrefab = gatePrefab; maze.startMarkerPrefab = startPrefab;

            bool usingFallbackHero = !hero;
            var player = hero ? (GameObject)PrefabUtility.InstantiatePrefab(hero) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            if (hero) RemoveMissingScriptsInHierarchy(player);
            player.name = "Runner"; player.transform.position = new Vector3(2f, .25f, 2f); player.transform.localScale = Vector3.one;
            foreach (var col in player.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            var cc = player.GetComponent<CharacterController>(); if (!cc) cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = .38f; cc.center = new Vector3(0,.9f,0);
            if (!player.GetComponent<RunnerController>()) player.AddComponent<RunnerController>();
            if (usingFallbackHero)
            {
                var primitiveRenderer = player.GetComponent<Renderer>();
                if (primitiveRenderer) primitiveRenderer.enabled = false;
                var rig = BuildFallbackCharacter(player, false, runnerMat, runnerAccentMat, gemMat);
                var runner = player.GetComponent<RunnerController>();
                runner.visualRoot = rig.root;
                rig.runner = runner;
            }
            var hand = new GameObject("Lantern"); hand.transform.SetParent(player.transform); hand.transform.localPosition = new Vector3(.35f,1.15f,.2f);
            var lamp = hand.AddComponent<Light>(); lamp.type = LightType.Point; lamp.color = new Color(1f,.55f,.25f); lamp.range = 7f; lamp.intensity = 2.2f;

            bool usingFallbackGuardian = !monster;
            var enemy = monster ? (GameObject)PrefabUtility.InstantiatePrefab(monster) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            if (monster) RemoveMissingScriptsInHierarchy(enemy);
            enemy.name = "TwilightGuardian"; enemy.transform.position = new Vector3(maze.width * maze.cellSize - maze.cellSize * .5f,.1f,maze.height * maze.cellSize - maze.cellSize * .5f);
            foreach (var col in enemy.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            if (!enemy.GetComponent<GuardianChase>()) enemy.AddComponent<GuardianChase>();
            var chase = enemy.GetComponent<GuardianChase>();
            if (usingFallbackGuardian)
            {
                var primitiveRenderer = enemy.GetComponent<Renderer>();
                if (primitiveRenderer) primitiveRenderer.enabled = false;
                var rig = BuildFallbackCharacter(enemy, true, guardianMat, portalMat, guardianEyeMat);
                rig.guardian = chase;
            } chase.player = player.transform; chase.maze = maze; chase.detectRange = 5f;
            var horn = new GameObject("GuardianHornGlow"); horn.transform.SetParent(enemy.transform,false); horn.transform.localPosition = new Vector3(0f,2.1f,0f);
            var hornLight = horn.AddComponent<Light>(); hornLight.type = LightType.Point; hornLight.color = new Color(1f,.12f,.28f); hornLight.range = 4f; hornLight.intensity = 3f; hornLight.enabled = false;
            chase.hornGlow = hornLight;
            var warningAudio = enemy.AddComponent<AudioSource>(); warningAudio.clip = CreateWarningClip(); warningAudio.loop = true; warningAudio.volume = .28f; warningAudio.spatialBlend = 1f; warningAudio.minDistance = 2f; warningAudio.maxDistance = 16f;
            chase.warning = warningAudio;

            var systems = new GameObject("GameSystems");
            systems.AddComponent<GameManager>();
            systems.AddComponent<MobilePerformanceProfile>();
            systems.AddComponent<TouchInput>();
            systems.AddComponent<AutoStartRun>();
            var bridgeObject = new GameObject("FlutterGameBridge");
            bridgeObject.AddComponent<FlutterGameBridge>();

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>(); camera.fieldOfView = 62f; camera.nearClipPlane = .08f; camera.allowHDR = false;
            var cameraData = cameraGo.AddComponent<UniversalAdditionalCameraData>(); cameraData.renderPostProcessing = false;
            cameraGo.AddComponent<AudioListener>();
            var follow = cameraGo.AddComponent<FollowCamera>(); follow.target = player.transform; follow.guardian = chase; follow.obstructionMask = LayerMask.GetMask("Default");

            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080); scaler.matchWidthOrHeight = .5f;
            var hud = canvasGo.AddComponent<HudPresenter>();
            // References are assigned below. Delay OnEnable so button listeners and
            // GameManager state synchronization bind only after the UI is complete.
            hud.enabled = false;
            TMP_Text AddText(string name, string value, Vector2 anchor, Vector2 size, int fontSize)
            {
                var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
                obj.transform.SetParent(canvasGo.transform,false);
                var rect = obj.GetComponent<RectTransform>(); rect.anchorMin=anchor; rect.anchorMax=anchor; rect.pivot=anchor; rect.anchoredPosition=Vector2.zero; rect.sizeDelta=size;
                var text = obj.GetComponent<TextMeshProUGUI>(); text.text=value; text.fontSize=fontSize; text.color=Color.white; text.alignment=TextAlignmentOptions.Center;
                return text;
            }
            RectTransform AddPanel(string name, Vector2 anchor, Vector2 size)
            {
                var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(canvasGo.transform, false);
                var rect = obj.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = anchor;
                rect.pivot = anchor;
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = size;
                var image = obj.GetComponent<Image>();
                image.color = new Color(.025f, .055f, .095f, .68f);
                image.raycastTarget = false;
                return rect;
            }
            hud.scorePanel = AddPanel("ScorePanel", new Vector2(.12f,.94f), new Vector2(250,62));
            hud.timerPanel = AddPanel("TimerPanel", new Vector2(.5f,.94f), new Vector2(190,72));
            hud.gemPanel = AddPanel("GemPanel", new Vector2(.78f,.94f), new Vector2(250,62));
            hud.timerText = AddText("Timer","60",new Vector2(.5f,.94f),new Vector2(220,90),52);
            hud.scoreText = AddText("Score","00000",new Vector2(.14f,.95f),new Vector2(220,70),30);
            hud.gemText = AddText("Gems","GEMS 00",new Vector2(.86f,.95f),new Vector2(240,70),28);
            hud.stageText = AddText("Stage","STAGE 1",new Vector2(.5f,.87f),new Vector2(260,60),22);
            hud.objectiveText = AddText("Objective","COLLECT EVERY GEM TO UNLOCK THE PORTAL",new Vector2(.5f,.69f),new Vector2(760,54),20);
            hud.objectiveText.color = new Color(.55f,.9f,1f);
            hud.chaseText = AddText("ChaseWarning","THE GUARDIAN IS NEAR",new Vector2(.5f,.78f),new Vector2(600,70),30);
            hud.chaseText.color = new Color(1f,.25f,.2f);
            hud.bestText = AddText("Best","BEST 0",new Vector2(.15f,.06f),new Vector2(220,60),22);
            hud.stateText = AddText("RunState","",new Vector2(.5f,.5f),new Vector2(760,220),38);
            hud.stateText.gameObject.SetActive(false);
            hud.touchGuide = AddText("TouchGuide","USE THE ON-SCREEN CONTROLS",new Vector2(.5f,.035f),new Vector2(760,48),17);
            hud.guardian = chase; hud.player = player.transform;

            GameObject MakeOverlayRoot(string name, Color backdrop)
            {
                var rootObject = new GameObject(name, typeof(RectTransform), typeof(Image));
                rootObject.transform.SetParent(canvasGo.transform, false);
                var rootRect = rootObject.GetComponent<RectTransform>();
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
                var rootImage = rootObject.GetComponent<Image>();
                rootImage.color = backdrop;
                rootImage.raycastTarget = true;
                return rootObject;
            }
            RectTransform AddOverlayPanel(string name, Transform parent, Vector2 anchor, Vector2 size, Color color)
            {
                var panelObject = new GameObject(name, typeof(RectTransform), typeof(Image));
                panelObject.transform.SetParent(parent, false);
                var panelRect = panelObject.GetComponent<RectTransform>();
                panelRect.anchorMin = panelRect.anchorMax = anchor;
                panelRect.pivot = new Vector2(.5f, .5f);
                panelRect.anchoredPosition = Vector2.zero;
                panelRect.sizeDelta = size;
                var panelImage = panelObject.GetComponent<Image>();
                panelImage.color = color;
                panelImage.raycastTarget = false;
                return panelRect;
            }
            TMP_Text AddOverlayText(string name, string value, Transform parent, Vector2 anchor,
                Vector2 size, int fontSize, Color color)
            {
                var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
                textObject.transform.SetParent(parent, false);
                var textRect = textObject.GetComponent<RectTransform>();
                textRect.anchorMin = textRect.anchorMax = anchor;
                textRect.pivot = new Vector2(.5f, .5f);
                textRect.anchoredPosition = Vector2.zero;
                textRect.sizeDelta = size;
                var label = textObject.GetComponent<TextMeshProUGUI>();
                label.text = value;
                label.fontSize = fontSize;
                label.color = color;
                label.alignment = TextAlignmentOptions.Center;
                label.enableAutoSizing = true;
                label.fontSizeMin = Mathf.Max(16, fontSize * .65f);
                label.fontSizeMax = fontSize;
                label.raycastTarget = false;
                return label;
            }
            Button AddOverlayButton(string name, string caption, Transform parent, Vector2 anchor,
                Vector2 size, Color color)
            {
                var buttonRect = AddOverlayPanel(name, parent, anchor, size, color);
                var button = buttonRect.gameObject.AddComponent<Button>();
                button.targetGraphic = buttonRect.GetComponent<Image>();
                button.targetGraphic.raycastTarget = true;
                var colors = button.colors;
                colors.normalColor = color;
                colors.highlightedColor = Color.Lerp(color, Color.white, .18f);
                colors.pressedColor = Color.Lerp(color, Color.black, .18f);
                button.colors = colors;
                AddOverlayText(name + "Label", caption, buttonRect, new Vector2(.5f,.5f),
                    size - new Vector2(24f,16f), 30, Color.white);
                return button;
            }

            var menuRoot = MakeOverlayRoot("TitleScreen", new Color(.012f,.025f,.055f,.96f));
            var menuCard = AddOverlayPanel("TitleCard", menuRoot.transform, new Vector2(.5f,.5f),
                new Vector2(1040f,680f), new Color(.035f,.075f,.13f,.98f));
            AddOverlayText("TitleEyebrow","AETHER MAZE  /  NIGHTFALL",menuCard,new Vector2(.5f,.83f),
                new Vector2(820f,54f),24,new Color(.38f,.85f,1f));
            AddOverlayText("GameTitle","LUMINARY\\nMAZE",menuCard,new Vector2(.5f,.64f),
                new Vector2(900f,190f),86,Color.white);
            AddOverlayText("TitleSubtitle","A living maze. A watching guardian. Find the light.",menuCard,
                new Vector2(.5f,.43f),new Vector2(900f,70f),27,new Color(.72f,.84f,.96f));
            hud.startButton = AddOverlayButton("StartButton","ENTER THE MAZE",menuCard,
                new Vector2(.5f,.25f),new Vector2(460f,100f),new Color(.04f,.48f,.68f,1f));
            hud.titleStats = AddOverlayText("TitleStats","BEST SCORE  0    •    STAGE  1",menuCard,
                new Vector2(.5f,.145f),new Vector2(850f,42f),19,new Color(.65f,.82f,.94f));
            AddOverlayText("TitleFooter","COLLECT THE AETHER GEMS  •  UNLOCK THE EXIT  •  SURVIVE",menuCard,
                new Vector2(.5f,.065f),new Vector2(900f,38f),16,new Color(.5f,.67f,.8f));
            hud.menuRoot = menuRoot;
            menuRoot.SetActive(true);

            var resultRoot = MakeOverlayRoot("ResultsScreen", new Color(.012f,.025f,.055f,.96f));
            var resultCard = AddOverlayPanel("ResultsCard", resultRoot.transform, new Vector2(.5f,.5f),
                new Vector2(1040f,620f), new Color(.035f,.075f,.13f,.99f));
            AddOverlayText("ResultsEyebrow","THE MAZE REMEMBERS",resultCard,new Vector2(.5f,.82f),
                new Vector2(820f,48f),22,new Color(.38f,.85f,1f));
            hud.resultTitle = AddOverlayText("ResultsTitle","MAZE CONQUERED",resultCard,new Vector2(.5f,.64f),
                new Vector2(900f,110f),58,Color.white);
            hud.resultSummary = AddOverlayText("ResultsSummary","",resultCard,new Vector2(.5f,.44f),
                new Vector2(900f,110f),26,new Color(.72f,.84f,.96f));
            hud.retryButton = AddOverlayButton("RetryButton","PLAY AGAIN",resultCard,
                new Vector2(.32f,.2f),new Vector2(380f,88f),new Color(.04f,.48f,.68f,1f));
            hud.menuButton = AddOverlayButton("MenuButton","TITLE SCREEN",resultCard,
                new Vector2(.69f,.2f),new Vector2(340f,88f),new Color(.18f,.25f,.38f,1f));
            hud.resultRoot = resultRoot;
            resultRoot.SetActive(false);

            // All HUD references now exist; enable once so OnEnable wires Start/Retry/Menu.
            hud.enabled = true;

            var mapGo = new GameObject("Minimap Camera");
            var mapCamera = mapGo.AddComponent<Camera>();
            mapCamera.orthographic = true; mapCamera.orthographicSize = 46f; mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(.035f,.045f,.08f); mapCamera.cullingMask = LayerMask.GetMask("Default");
            var mapFollow = mapGo.AddComponent<MinimapFollow>(); mapFollow.maze = maze;
            Directory.CreateDirectory("Assets/LuminaryMaze/Settings");
            var mapTexture = new RenderTexture(256,256,16,RenderTextureFormat.ARGB32) { name = "LuminaryMinimap" };
            const string mapTexturePath = "Assets/LuminaryMaze/Settings/LuminaryMinimap.renderTexture";
            if (AssetDatabase.LoadAssetAtPath<RenderTexture>(mapTexturePath) != null) AssetDatabase.DeleteAsset(mapTexturePath);
            AssetDatabase.CreateAsset(mapTexture, mapTexturePath);
            mapCamera.targetTexture = mapTexture;
            var mapObject = new GameObject("Minimap", typeof(RectTransform), typeof(RawImage));
            mapObject.transform.SetParent(canvasGo.transform,false);
            var mapRect = mapObject.GetComponent<RectTransform>();
            mapRect.anchorMin = new Vector2(.96f,.82f); mapRect.anchorMax = new Vector2(.96f,.82f);
            mapRect.pivot = new Vector2(1f,1f); mapRect.anchoredPosition = new Vector2(-22f,-104f); mapRect.sizeDelta = new Vector2(170,170);
            hud.minimapRect = mapRect;
            var mapRawImage = mapObject.GetComponent<RawImage>();
            mapRawImage.texture = mapTexture;
            mapRawImage.raycastTarget = false;
            var mapOutline = mapObject.AddComponent<Outline>();
            mapOutline.effectColor = new Color(.35f,.82f,1f,.85f);
            mapOutline.effectDistance = new Vector2(3f,-3f);

            var sunGo = new GameObject("Twilight Moonlight"); var sun = sunGo.AddComponent<Light>(); sun.type=LightType.Directional; sun.color=new Color(.48f,.55f,1f); sun.intensity=.75f; sun.shadows=LightShadows.None; sunGo.transform.rotation=Quaternion.Euler(45,-35,0);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight=new Color(.12f,.15f,.25f);
            RenderSettings.fog=true; RenderSettings.fogColor=new Color(.08f,.1f,.2f); RenderSettings.fogMode=FogMode.ExponentialSquared; RenderSettings.fogDensity=.012f;
            var volumeGo = new GameObject("Twilight Bloom Volume");
            var volume = volumeGo.AddComponent<Volume>(); volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Directory.CreateDirectory("Assets/LuminaryMaze/Settings");
            const string profilePath = "Assets/LuminaryMaze/Settings/TwilightVolumeProfile.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath) != null) AssetDatabase.DeleteAsset(profilePath);
            AssetDatabase.CreateAsset(profile, profilePath);
            var bloom = profile.Add<Bloom>(true); bloom.intensity.overrideState = true; bloom.intensity.value = 1.15f;
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.1f;
            var color = profile.Add<ColorAdjustments>(true); color.postExposure.overrideState = true; color.postExposure.value = -.15f;
            color.contrast.overrideState = true; color.contrast.value = 12f;
            var vignette = profile.Add<Vignette>(true); vignette.intensity.overrideState = true; vignette.intensity.value = .18f;
            volume.sharedProfile = profile;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath,true) };
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Luminary Maze art import and playable scene assembly completed. Imported source assets remain under Assets/LuminaryMaze/Art/Imported.");
        }
    }
}
#endif
