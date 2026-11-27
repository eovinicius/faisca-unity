using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Faisca.EditorTools
{
    /// <summary>
    /// Gerador do projeto FAÍSCA dentro da Unity.
    ///
    /// Menu "Faísca > 1. Gerar projeto completo":
    ///   1. configura a importação dos sprites (pixel art, 16 PPU, filtro Point) e áudios;
    ///   2. cria os Tiles, as AnimationClips e os Animator Controllers (com parâmetros e transições);
    ///   3. cria os Prefabs (jogador, inimigos, itens, checkpoint, portal, plataforma móvel);
    ///   4. lê os mapas ASCII (Assets/Faisca/Levels/*.txt) e monta as cenas com Tilemaps;
    ///   5. cria Menu Principal e tela Final, e configura Build Settings e Player Settings.
    ///
    /// Menu "Faísca > 2. Exportar jogo" gera o executável em Builds/.
    /// </summary>
    [InitializeOnLoad]
    public static class FaiscaProjectBuilder
    {
        const string Root = "Assets/Faisca";
        const string SpritesDir = Root + "/Art/Sprites";
        const string ResourcesUI = Root + "/Resources/UI";
        const string AudioDir = Root + "/Resources/Audio";
        const string LevelsDir = Root + "/Levels";
        const string ScenesDir = Root + "/Scenes";
        const string Gen = Root + "/Generated";
        const string TilesDir = Gen + "/Tiles";
        const string AnimDir = Gen + "/Animations";
        const string PrefabDir = Gen + "/Prefabs";

        static readonly Color SkyColor = new Color32(20, 18, 40, 255);

        static FaiscaProjectBuilder()
        {
            EditorApplication.delayCall += AutoSetupPrompt;
        }

        static void AutoSetupPrompt()
        {
            if (SessionState.GetBool("faisca_setup_prompted", false)) return;
            SessionState.SetBool("faisca_setup_prompted", true);
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenesDir + "/MainMenu.unity")) return;
            if (EditorUtility.DisplayDialog("Faísca",
                    "As cenas do jogo ainda não foram geradas.\n\nGerar agora (sprites, animações, prefabs e as 4 fases)?",
                    "Gerar agora", "Depois"))
                BuildEverything();
        }

        // =====================================================================
        [MenuItem("Faísca/1. Gerar projeto completo", false, 1)]
        public static void BuildEverything()
        {
            try
            {
                Progress("Configurando importação de sprites e áudio...", 0.05f);
                _sprites = null;
                ConfigureImporters();

                Progress("Limpando assets gerados...", 0.15f);
                if (AssetDatabase.IsValidFolder(Gen)) AssetDatabase.DeleteAsset(Gen);
                EnsureFolder(TilesDir);
                EnsureFolder(AnimDir);
                EnsureFolder(PrefabDir);
                EnsureFolder(ScenesDir);

                Progress("Criando tiles...", 0.25f);
                var tiles = CreateTiles();

                Progress("Criando animações e Animator Controllers...", 0.35f);
                var ctrls = CreateAnimators();

                Progress("Criando prefabs...", 0.5f);
                var prefabs = CreatePrefabs(ctrls);

                var levelFiles = Directory.GetFiles(LevelsDir, "Level*.txt").OrderBy(f => f).ToArray();
                for (int i = 0; i < levelFiles.Length; i++)
                {
                    Progress($"Montando fase {i + 1}...", 0.55f + 0.08f * i);
                    BuildLevelScene(i, levelFiles[i], tiles, prefabs);
                }

                Progress("Criando menu e tela final...", 0.9f);
                BuildMenuScene();
                BuildEndingScene();
                ConfigureBuildSettings(levelFiles.Length);
                ConfigurePlayerSettings();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            EditorSceneManager.OpenScene(ScenesDir + "/MainMenu.unity");
            EditorUtility.DisplayDialog("Faísca",
                "Projeto gerado com sucesso!\n\n• Aperte Play para jogar a partir do Menu Principal.\n" +
                "• Use 'Faísca > 2. Exportar jogo (Windows)' para gerar o executável.", "OK");
        }

        [MenuItem("Faísca/2. Exportar jogo (Windows)", false, 20)]
        public static void BuildWindows() => BuildGame(BuildTarget.StandaloneWindows64, "Builds/Windows/Faisca.exe");

        [MenuItem("Faísca/2. Exportar jogo (macOS)", false, 21)]
        public static void BuildMac() => BuildGame(BuildTarget.StandaloneOSX, "Builds/macOS/Faisca.app");

        [MenuItem("Faísca/2. Exportar jogo (Linux)", false, 22)]
        public static void BuildLinux() => BuildGame(BuildTarget.StandaloneLinux64, "Builds/Linux/Faisca.x86_64");

        [MenuItem("Faísca/3. Abrir Menu Principal", false, 40)]
        public static void OpenMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenesDir + "/MainMenu.unity");
        }

        [MenuItem("Faísca/Apagar progresso salvo (PlayerPrefs)", false, 60)]
        public static void ClearSave()
        {
            PlayerPrefs.DeleteKey("faisca_unlocked");
            PlayerPrefs.DeleteKey("faisca_highscore");
            PlayerPrefs.Save();
            Debug.Log("[Faísca] Progresso apagado.");
        }

        static void BuildGame(BuildTarget target, string path)
        {
            if (!File.Exists(ScenesDir + "/MainMenu.unity")) BuildEverything();
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = target,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Faísca] Build concluído: {path} ({report.summary.totalSize / (1024 * 1024)} MB)");
                EditorUtility.RevealInFinder(path);
            }
            else
            {
                EditorUtility.DisplayDialog("Faísca", "O build falhou. Verifique se o módulo de build da plataforma está instalado no Unity Hub e veja o Console.", "OK");
            }
        }

        static void Progress(string msg, float p) => EditorUtility.DisplayProgressBar("Faísca", msg, p);

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // =====================================================================
        // 1. Importação
        // =====================================================================
        static void ConfigureImporters()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { SpritesDir, ResourcesUI });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                string name = Path.GetFileNameWithoutExtension(path);

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 16;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.isReadable = false;

                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = PivotFor(name);
                s.spriteMeshType = SpriteMeshType.FullRect;
                s.spriteGenerateFallbackPhysicsShape = true;
                imp.SetTextureSettings(s);
                imp.SaveAndReimport();
            }

            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                var st = imp.defaultSampleSettings;
                bool music = Path.GetFileName(path).StartsWith("music_");
                st.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                st.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
                st.quality = 0.7f;
                imp.defaultSampleSettings = st;
                imp.SaveAndReimport();
            }
            AssetDatabase.Refresh();
        }

        static Vector2 PivotFor(string name)
        {
            string[] bottom = { "Player_", "Ferrugem_", "Turbo_", "Drone_", "Checkpoint_", "Door_", "BG_" };
            foreach (var b in bottom)
                if (name.StartsWith(b)) return new Vector2(0.5f, 0f);
            return new Vector2(0.5f, 0.5f);
        }

        static Dictionary<string, Sprite> _sprites;

        static Sprite S(string name)
        {
            if (_sprites == null)
            {
                _sprites = new Dictionary<string, Sprite>();
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { SpritesDir }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    var sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                    if (sp != null) _sprites[Path.GetFileNameWithoutExtension(p)] = sp;
                }
            }
            if (_sprites.TryGetValue(name, out var s)) return s;
            Debug.LogError("[Faísca] Sprite não encontrado: " + name);
            return null;
        }

        static Sprite[] Frames(string prefix, int count)
        {
            var arr = new Sprite[count];
            for (int i = 0; i < count; i++) arr[i] = S($"{prefix}_{i}");
            return arr;
        }

        // =====================================================================
        // 2. Tiles
        // =====================================================================
        static Dictionary<string, Tile> CreateTiles()
        {
            var dict = new Dictionary<string, Tile>();
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { SpritesDir + "/Tiles" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                string name = Path.GetFileNameWithoutExtension(p);
                if (!name.StartsWith("Tile_")) continue;
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                tile.colliderType = name.StartsWith("Tile_spikes") ? Tile.ColliderType.Sprite : Tile.ColliderType.Grid;
                AssetDatabase.CreateAsset(tile, $"{TilesDir}/{name}.asset");
                dict[name] = tile;
            }
            return dict;
        }

        // =====================================================================
        // 3. Animações (AnimationClips + Animator Controllers)
        // =====================================================================
        static AnimationClip Clip(string name, Sprite[] frames, float fps, bool loop)
        {
            var clip = new AnimationClip { frameRate = fps, name = name };
            var binding = new EditorCurveBinding { type = typeof(SpriteRenderer), path = "", propertyName = "m_Sprite" };
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, $"{AnimDir}/{name}.anim");
            return clip;
        }

        static AnimatorStateTransition AnyTo(AnimatorStateMachine sm, AnimatorState to)
        {
            var t = sm.AddAnyStateTransition(to);
            t.hasExitTime = false;
            t.duration = 0f;
            t.canTransitionToSelf = false;
            return t;
        }

        static AnimatorController SimpleLoop(string name, AnimationClip clip)
        {
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{AnimDir}/{name}.controller");
            var sm = ctrl.layers[0].stateMachine;
            var st = sm.AddState(clip.name);
            st.motion = clip;
            sm.defaultState = st;
            return ctrl;
        }

        static Dictionary<string, RuntimeAnimatorController> CreateAnimators()
        {
            var d = new Dictionary<string, RuntimeAnimatorController>();

            // ---------------- Jogador
            var idle = Clip("Player_Idle", Frames("Player_idle", 4), 5f, true);
            var run = Clip("Player_Run", Frames("Player_run", 6), 12f, true);
            var jump = Clip("Player_Jump", Frames("Player_jump", 1), 10f, false);
            var fall = Clip("Player_Fall", Frames("Player_fall", 1), 10f, false);
            var climb = Clip("Player_Climb", Frames("Player_climb", 2), 8f, true);
            var hurt = Clip("Player_Hurt", Frames("Player_hurt", 1), 10f, false);

            var pc = AnimatorController.CreateAnimatorControllerAtPath($"{AnimDir}/Player.controller");
            pc.AddParameter("Speed", AnimatorControllerParameterType.Float);
            pc.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            pc.AddParameter("VelY", AnimatorControllerParameterType.Float);
            pc.AddParameter("Climbing", AnimatorControllerParameterType.Bool);
            pc.AddParameter("Hurt", AnimatorControllerParameterType.Bool);
            pc.AddParameter("RunSpeedMul", AnimatorControllerParameterType.Float);
            pc.AddParameter("ClimbSpeedMul", AnimatorControllerParameterType.Float);
            var sm = pc.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
            var sRun = sm.AddState("Run"); sRun.motion = run;
            sRun.speedParameterActive = true; sRun.speedParameter = "RunSpeedMul";
            var sJump = sm.AddState("Jump"); sJump.motion = jump;
            var sFall = sm.AddState("Fall"); sFall.motion = fall;
            var sClimb = sm.AddState("Climb"); sClimb.motion = climb;
            sClimb.speedParameterActive = true; sClimb.speedParameter = "ClimbSpeedMul";
            var sHurt = sm.AddState("Hurt"); sHurt.motion = hurt;
            sm.defaultState = sIdle;

            AnyTo(sm, sHurt).AddCondition(AnimatorConditionMode.If, 0, "Hurt");

            var t = AnyTo(sm, sClimb);
            t.AddCondition(AnimatorConditionMode.If, 0, "Climbing");
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Hurt");

            t = AnyTo(sm, sIdle);
            t.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Climbing");
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Hurt");
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            t = AnyTo(sm, sRun);
            t.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Climbing");
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Hurt");
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            t = AnyTo(sm, sJump);
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Climbing");
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Hurt");
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VelY");

            t = AnyTo(sm, sFall);
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Climbing");
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Hurt");
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "VelY");
            d["Player"] = pc;

            // ---------------- Inimigos e itens
            d["Ferrugem"] = SimpleLoop("Ferrugem", Clip("Ferrugem_Walk", Frames("Ferrugem_walk", 4), 8f, true));
            d["Turbo"] = SimpleLoop("Turbo", Clip("Turbo_Walk", Frames("Turbo_walk", 4), 14f, true));
            d["Drone"] = SimpleLoop("Drone", Clip("Drone_Fly", Frames("Drone_fly", 4), 16f, true));
            d["Cell"] = SimpleLoop("EnergyCell", Clip("Cell_Spin", Frames("Cell_spin", 6), 10f, true));
            d["Life"] = SimpleLoop("ExtraLife", Clip("Life_Pulse", Frames("Life_pulse", 4), 6f, true));
            d["Door"] = SimpleLoop("ExitDoor", Clip("Door_Idle", Frames("Door_idle", 4), 8f, true));

            // ---------------- Checkpoint (Off -> On)
            var cOff = Clip("Checkpoint_Off", new[] { S("Checkpoint_off_0") }, 4f, true);
            var cOn = Clip("Checkpoint_On", Frames("Checkpoint_on", 2), 4f, true);
            var cc = AnimatorController.CreateAnimatorControllerAtPath($"{AnimDir}/Checkpoint.controller");
            cc.AddParameter("Active", AnimatorControllerParameterType.Bool);
            var csm = cc.layers[0].stateMachine;
            var sOff = csm.AddState("Off"); sOff.motion = cOff;
            var sOn = csm.AddState("On"); sOn.motion = cOn;
            csm.defaultState = sOff;
            var tr = sOff.AddTransition(sOn);
            tr.hasExitTime = false;
            tr.duration = 0f;
            tr.AddCondition(AnimatorConditionMode.If, 0, "Active");
            d["Checkpoint"] = cc;

            AssetDatabase.SaveAssets();
            return d;
        }

        // =====================================================================
        // 4. Prefabs
        // =====================================================================
        static GameObject Visual(GameObject root, Sprite sprite, RuntimeAnimatorController ctrl, int order, out SpriteRenderer sr)
        {
            var v = new GameObject("Visual");
            v.transform.SetParent(root.transform, false);
            sr = v.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (ctrl != null)
            {
                var an = v.AddComponent<Animator>();
                an.runtimeAnimatorController = ctrl;
            }
            return v;
        }

        static GameObject SavePrefab(GameObject go, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        static Dictionary<string, GameObject> CreatePrefabs(Dictionary<string, RuntimeAnimatorController> c)
        {
            var d = new Dictionary<string, GameObject>();

            var noFriction = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(noFriction, $"{Gen}/NoFriction.physicsMaterial2D");

            // ---------------- Jogador
            {
                var go = new GameObject("Player");
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 3.6f;
                rb.freezeRotation = true;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.62f, 0.84f);
                col.edgeRadius = 0.04f;
                col.offset = new Vector2(0f, 0.46f);
                col.sharedMaterial = noFriction;
                var vis = Visual(go, S("Player_idle_0"), c["Player"], 10, out var sr);
                var pc = go.AddComponent<PlayerController>();
                pc.visual = vis.transform;
                pc.spriteRenderer = sr;
                pc.animator = vis.GetComponent<Animator>();
                d["Player"] = SavePrefab(go, "Player");
            }

            // ---------------- Inimigos terrestres
            GameObject Patrol(string name, string sprite, RuntimeAnimatorController ctrl, float speed, Color burst)
            {
                var go = new GameObject(name);
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.8f, 0.62f);
                col.offset = new Vector2(0f, 0.32f);
                Visual(go, S(sprite), ctrl, 8, out var sr);
                var e = go.AddComponent<PatrolEnemy>();
                e.speed = speed;
                e.spriteRenderer = sr;
                e.visual = sr.transform;
                e.burstColor = burst;
                return SavePrefab(go, name);
            }
            d["Ferrugem"] = Patrol("Ferrugem", "Ferrugem_walk_0", c["Ferrugem"], 1.6f, new Color32(190, 104, 64, 255));
            d["Turbo"] = Patrol("FerrugemTurbo", "Turbo_walk_0", c["Turbo"], 3.1f, new Color32(228, 59, 68, 255));

            // ---------------- Drones
            GameObject Drone(string name, bool vertical)
            {
                var go = new GameObject(name);
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.36f;
                col.offset = new Vector2(0f, 0.5f);
                Visual(go, S("Drone_fly_0"), c["Drone"], 8, out var sr);
                var e = go.AddComponent<FlyingEnemy>();
                e.vertical = vertical;
                e.amplitude = vertical ? 2f : 2.5f;
                e.spriteRenderer = sr;
                e.visual = sr.transform;
                return SavePrefab(go, name);
            }
            d["DroneH"] = Drone("DroneHorizontal", false);
            d["DroneV"] = Drone("DroneVertical", true);

            // ---------------- Itens
            GameObject Item(string name, string sprite, RuntimeAnimatorController ctrl, Collectible.Kind kind)
            {
                var go = new GameObject(name);
                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.36f;
                var vis = Visual(go, S(sprite), ctrl, 5, out _);
                var item = go.AddComponent<Collectible>();
                item.type = kind;
                item.visual = vis.transform;
                return SavePrefab(go, name);
            }
            d["Cell"] = Item("EnergyCell", "Cell_spin_0", c["Cell"], Collectible.Kind.EnergyCell);
            d["Life"] = Item("ExtraLife", "Life_pulse_0", c["Life"], Collectible.Kind.ExtraLife);

            // ---------------- Checkpoint
            {
                var go = new GameObject("Checkpoint");
                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.9f, 2f);
                col.offset = new Vector2(0f, 1f);
                var vis = Visual(go, S("Checkpoint_off_0"), c["Checkpoint"], 4, out _);
                go.AddComponent<Checkpoint>().animator = vis.GetComponent<Animator>();
                d["Checkpoint"] = SavePrefab(go, "Checkpoint");
            }

            // ---------------- Portal de saída
            {
                var go = new GameObject("ExitDoor");
                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.9f, 1.6f);
                col.offset = new Vector2(0f, 0.8f);
                Visual(go, S("Door_idle_0"), c["Door"], 3, out _);
                go.AddComponent<ExitDoor>();
                d["Door"] = SavePrefab(go, "ExitDoor");
            }

            // ---------------- Plataforma móvel (one-way)
            {
                var go = new GameObject("MovingPlatform");
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(3f, 0.5f);
                col.offset = new Vector2(0f, 0.25f);
                col.usedByEffector = true;
                var eff = go.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 160f;
                eff.useColliderMask = false;
                Visual(go, S("MovingPlatform"), null, 2, out _);
                go.AddComponent<MovingPlatform>();
                d["Platform"] = SavePrefab(go, "MovingPlatform");
            }

            AssetDatabase.SaveAssets();
            return d;
        }

        // =====================================================================
        // 5. Cenas
        // =====================================================================
        class LevelMap
        {
            public string[] rows;
            public int W, H;

            public char At(int x, int y)
            {
                if (y < 0 || y >= H || x < 0 || x >= W) return '\0';
                string r = rows[H - 1 - y];
                return x < r.Length ? r[x] : '.';
            }

            public bool Solid(int x, int y)
            {
                char c = At(x, y);
                if (c == '\0') return true; // fora do mapa: sem borda desenhada
                return c == '#' || c == 'X';
            }
        }

        static Camera CreateCamera(Vector3 pos)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = pos;
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.75f; // 13,5 tiles de altura = escala inteira (5x) em 1080p
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SkyColor;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            go.AddComponent<AudioListener>();
            return cam;
        }

        /// <summary>
        /// Em projetos URP (template "Universal 2D") os sprites usam material "Lit";
        /// uma luz 2D global garante que tudo apareça com a cor original.
        /// Feito por reflexão para o projeto compilar também sem o pacote URP.
        /// </summary>
        static void AddGlobalLightIfURP()
        {
            var type = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            if (type == null) return;
            try
            {
                var go = new GameObject("Global Light 2D");
                var light = go.AddComponent(type);
                var prop = type.GetProperty("lightType");
                if (prop == null || !prop.CanWrite)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                    return;
                }
                prop.SetValue(light, Enum.Parse(prop.PropertyType, "Global"));
                var intensity = type.GetProperty("intensity");
                if (intensity != null && intensity.CanWrite) intensity.SetValue(light, 1f);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Faísca] Não foi possível criar a luz 2D global: " + e.Message);
            }
        }

        static void CreateBackground(Camera cam, float scrollBase)
        {
            AddGlobalLightIfURP();
            var root = new GameObject("Background");
            // céu em degradê preso à câmera
            var sky = new GameObject("Sky");
            sky.transform.SetParent(cam.transform, false);
            sky.transform.localPosition = new Vector3(0f, -6.75f, 20f);
            sky.transform.localScale = new Vector3(200f, 1f, 1f);
            var ssr = sky.AddComponent<SpriteRenderer>();
            ssr.sprite = S("BG_sky");
            ssr.sortingOrder = -100;

            void Layer(string name, string sprite, float follow, int order, float autoScroll)
            {
                var layer = new GameObject(name);
                layer.transform.SetParent(root.transform, false);
                var p = layer.AddComponent<ParallaxLayer>();
                p.follow = follow;
                p.width = 30f;
                p.autoScroll = autoScroll;
                for (int i = -1; i <= 1; i++)
                {
                    var part = new GameObject($"{name}_{i + 1}");
                    part.transform.SetParent(layer.transform, false);
                    part.transform.localPosition = new Vector3(i * 30f, 0f, 0f);
                    var sr = part.AddComponent<SpriteRenderer>();
                    sr.sprite = S(sprite);
                    sr.sortingOrder = order;
                }
            }
            Layer("Stars", "BG_stars", 0.97f, -90, scrollBase * 0.2f);
            Layer("City", "BG_city", 0.88f, -80, scrollBase * 0.5f);
            Layer("Factory", "BG_factory", 0.7f, -70, scrollBase);
        }

        static Tilemap CreateTilemap(Transform grid, string name, int order, bool collider, bool trigger, bool composite, bool oneWay)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid, false);
            var tm = go.AddComponent<Tilemap>();
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = order;
            if (!collider) return tm;

            if (composite)
            {
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;
            }
            var tc = go.AddComponent<TilemapCollider2D>();
            tc.isTrigger = trigger;
            if (composite)
            {
#if UNITY_2023_1_OR_NEWER
                tc.compositeOperation = Collider2D.CompositeOperation.Merge;
#else
                tc.usedByComposite = true;
#endif
                var cc = go.AddComponent<CompositeCollider2D>();
                cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
                cc.isTrigger = trigger;
                if (oneWay)
                {
                    cc.usedByEffector = true;
                    var eff = go.AddComponent<PlatformEffector2D>();
                    eff.useOneWay = true;
                    eff.surfaceArc = 160f;
                    eff.useColliderMask = false;
                }
            }
            return tm;
        }

        static GameObject Place(GameObject prefab, Vector3 pos, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go;
        }

        static readonly string[] Titles =
        {
            "Pátio de Sucata", "Esteiras e Escadas", "Torres de Resfriamento", "Núcleo do Gerador"
        };

        static void BuildLevelScene(int index, string file, Dictionary<string, Tile> tiles, Dictionary<string, GameObject> prefabs)
        {
            var lines = File.ReadAllLines(file).Where(l => l.Length > 0).ToArray();
            var map = new LevelMap { rows = lines, H = lines.Length, W = lines.Max(l => l.Length) };

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Na Unity 6.x, NewScene descarrega assets sem uso e invalida as referências aos
            // tiles criados antes; recarrega-os do disco para que SetTile funcione.
            foreach (var k in tiles.Keys.ToList())
                tiles[k] = AssetDatabase.LoadAssetAtPath<Tile>($"{TilesDir}/{k}.asset");

            // ---- grid e tilemaps
            var gridGo = new GameObject("Grid");
            gridGo.AddComponent<Grid>();
            var solid = CreateTilemap(gridGo.transform, "Solid", 0, true, false, true, false);
            var oneWay = CreateTilemap(gridGo.transform, "OneWay", 1, true, false, true, true);
            var ladders = CreateTilemap(gridGo.transform, "Ladders", -1, false, false, false, false);
            var spikes = CreateTilemap(gridGo.transform, "Spikes", 0, true, true, false, false);
            spikes.gameObject.AddComponent<Hazard>().respawnPlayer = false;
            var sludge = CreateTilemap(gridGo.transform, "Sludge", 12, true, true, false, false);
            sludge.gameObject.AddComponent<Hazard>().respawnPlayer = true;

            var entities = new GameObject("Entities").transform;
            var enemies = new GameObject("Enemies").transform;
            var items = new GameObject("Items").transform;
            GameObject player = null;

            bool IsOneWayChar(int x, int y)
            {
                char c = map.At(x, y);
                return c == '=';
            }

            for (int y = 0; y < map.H; y++)
            {
                for (int x = 0; x < map.W; x++)
                {
                    char ch = map.At(x, y);
                    var cell = new Vector3Int(x, y, 0);
                    var center = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    var feet = new Vector3(x + 0.5f, y, 0f);
                    switch (ch)
                    {
                        case '#':
                        {
                            int t = map.Solid(x, y + 1) ? 0 : 1;
                            int l = map.Solid(x - 1, y) ? 0 : 1;
                            int r = map.Solid(x + 1, y) ? 0 : 1;
                            solid.SetTile(cell, tiles[$"Tile_metal_{t}{l}{r}"]);
                            break;
                        }
                        case 'X':
                            solid.SetTile(cell, tiles["Tile_crate"]);
                            break;
                        case '=':
                        {
                            bool lw = IsOneWayChar(x - 1, y) || map.At(x - 1, y) == 'H';
                            bool rw = IsOneWayChar(x + 1, y) || map.At(x + 1, y) == 'H';
                            string k = lw && rw ? "mid" : (!lw && !rw ? "mid" : (lw ? "right" : "left"));
                            oneWay.SetTile(cell, tiles[$"Tile_girder_{k}"]);
                            break;
                        }
                        case 'H':
                        {
                            ladders.SetTile(cell, tiles["Tile_ladder"]);
                            bool top = map.At(x, y + 1) != 'H';
                            bool bridge = IsOneWayChar(x - 1, y) || IsOneWayChar(x + 1, y);
                            if (top || bridge) oneWay.SetTile(cell, tiles["Tile_ladder_top"]);
                            break;
                        }
                        case '^':
                            spikes.SetTile(cell, tiles["Tile_spikes_up"]);
                            break;
                        case 'v':
                            spikes.SetTile(cell, tiles["Tile_spikes_down"]);
                            break;
                        case '~':
                            sludge.SetTile(cell, tiles[map.At(x, y + 1) == '~' ? "Tile_sludge_fill" : "Tile_sludge_top"]);
                            break;
                        case 'P':
                            player = Place(prefabs["Player"], feet + Vector3.up * 0.02f, entities);
                            break;
                        case 'e':
                            Place(prefabs["Ferrugem"], feet, enemies);
                            break;
                        case 'r':
                            Place(prefabs["Turbo"], feet, enemies);
                            break;
                        case 'f':
                            Place(prefabs["DroneH"], feet, enemies);
                            break;
                        case 'd':
                            Place(prefabs["DroneV"], feet, enemies);
                            break;
                        case 'o':
                            Place(prefabs["Cell"], center, items);
                            break;
                        case '+':
                            Place(prefabs["Life"], center, items);
                            break;
                        case 'C':
                            Place(prefabs["Checkpoint"], feet, entities);
                            break;
                        case 'E':
                            Place(prefabs["Door"], feet, entities);
                            break;
                        case 'M':
                        {
                            int n = 1;
                            while (map.At(x + n, y) == '-') n++;
                            var go = Place(prefabs["Platform"], new Vector3(x + 1.5f, y + 0.5f, 0f), entities);
                            var mp = go.GetComponent<MovingPlatform>();
                            mp.pointA = new Vector2(x + 1.5f, y + 0.5f);
                            mp.pointB = new Vector2(x + n - 1.5f, y + 0.5f);
                            break;
                        }
                        case 'V':
                        {
                            int n = 0;
                            while (map.At(x, y - n - 1) == '|') n++;
                            var go = Place(prefabs["Platform"], new Vector3(x + 1.5f, y + 0.5f, 0f), entities);
                            var mp = go.GetComponent<MovingPlatform>();
                            mp.pointA = new Vector2(x + 1.5f, y + 0.5f);
                            mp.pointB = new Vector2(x + 1.5f, y - n + 0.5f);
                            mp.speed = 2f;
                            break;
                        }
                    }
                }
            }
            solid.CompressBounds();
            oneWay.CompressBounds();

            // Gera agora a geometria dos colisores (a Unity 6.x salvaria o CompositeCollider2D vazio).
            foreach (var tm in new[] { solid, oneWay, ladders, spikes, sludge })
            {
                var tcol = tm.GetComponent<TilemapCollider2D>();
                if (tcol != null) tcol.ProcessTilemapChanges();
                var comp = tm.GetComponent<CompositeCollider2D>();
                if (comp != null) comp.GenerateGeometry();
            }

            // ---- paredes invisíveis nas bordas
            var bounds = new GameObject("LevelBounds");
            var left = bounds.AddComponent<BoxCollider2D>();
            left.offset = new Vector2(-0.5f, map.H);
            left.size = new Vector2(1f, map.H * 4f);
            var right = bounds.AddComponent<BoxCollider2D>();
            right.offset = new Vector2(map.W + 0.5f, map.H);
            right.size = new Vector2(1f, map.H * 4f);

            // ---- câmera e fundo
            Vector3 start = player != null ? player.transform.position : new Vector3(3, 3, 0);
            var cam = CreateCamera(new Vector3(start.x, start.y + 2f, -10f));
            var follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = player != null ? player.transform : null;
            follow.bounds = new Rect(0f, 0f, map.W, Mathf.Max(map.H, 13.5f));
            CreateBackground(cam, 0f);

            // ---- gerenciador da fase
            var lmGo = new GameObject("LevelManager");
            var lm = lmGo.AddComponent<LevelManager>();
            lm.levelIndex = index;
            lm.levelTitle = index < Titles.Length ? Titles[index] : $"Setor {index + 1}";
            lm.musicTrack = index == 3 ? "music_final" : "music_level";
            lm.killY = -2f;
            lm.levelSize = new Vector2(map.W, map.H);
            lm.player = player != null ? player.GetComponent<PlayerController>() : null;
            lm.ladderTilemap = ladders;
            lm.oneWayCollider = oneWay.GetComponent<CompositeCollider2D>();

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Level{index + 1:00}.unity");
        }

        static void BuildMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = CreateCamera(new Vector3(0f, 6.75f, -10f));
            CreateBackground(cam, 1.2f);
            new GameObject("MainMenu").AddComponent<MainMenu>();
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/MainMenu.unity");
        }

        static void BuildEndingScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = CreateCamera(new Vector3(0f, 6.75f, -10f));
            CreateBackground(cam, 0.6f);
            new GameObject("Ending").AddComponent<EndingScreen>();
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Ending.unity");
        }

        // =====================================================================
        // 6. Build / Player settings
        // =====================================================================
        static void ConfigureBuildSettings(int levelCount)
        {
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene($"{ScenesDir}/MainMenu.unity", true) };
            for (int i = 0; i < levelCount; i++)
                list.Add(new EditorBuildSettingsScene($"{ScenesDir}/Level{i + 1:00}.unity", true));
            list.Add(new EditorBuildSettingsScene($"{ScenesDir}/Ending.unity", true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        static void ConfigurePlayerSettings()
        {
            PlayerSettings.productName = "Faísca";
            PlayerSettings.companyName = "Vinicius";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
        }
    }
}
