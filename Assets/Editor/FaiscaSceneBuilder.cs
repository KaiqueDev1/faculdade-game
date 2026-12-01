#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Faisca.EditorTools
{
    /// <summary>
    /// Monta automaticamente todas as cenas do jogo (menu, 4 fases, game over e vitória)
    /// com a arte de Assets/Art, as animações (Animator) e os sons de Assets/Audio.
    /// Menu: Faísca > Montar todas as cenas.
    ///
    /// ATENÇÃO: apaga o conteúdo das cenas MainMenu, Fase1-4, GameOver e Vitoria
    /// (mantém só a Main Camera e a Global Light 2D) e monta tudo de novo.
    /// </summary>
    public static class FaiscaSceneBuilder
    {
        private const string SceneDir = "Assets/Scenes";
        private const string Art = "Assets/Art";
        private const string AnimDir = "Assets/Art/Animations";
        private const string AudioDir = "Assets/Audio";
        private const string PlaceholderDir = "Assets/Art/Placeholder";

        private static Sprite sqr;
        private static PhysicsMaterial2D noFriction;
        private static int groundLayer, playerLayer, enemyLayer;

        // controllers prontos
        private static RuntimeAnimatorController playerCtrl, cinzentoCtrl, fumacentoCtrl, fogueiraCtrl,
            brasaCtrl, fragmentoCtrl, coracaoCtrl, saidaCtrl;

        // ------------------------------------------------------------------ menu

        [MenuItem("Faísca/Montar todas as cenas", priority = 0)]
        public static void BuildAll()
        {
            if (!EnsureTmp()) return;
            if (!EnsureLayers()) return;

            if (!EditorUtility.DisplayDialog("Montar cenas",
                    "Isso vai APAGAR o conteúdo atual das cenas MainMenu, Fase1, Fase2, Fase3, Fase4, GameOver e Vitoria e montar tudo de novo com a arte, animações e sons.\n\nContinuar?",
                    "Montar", "Cancelar"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                EditorUtility.DisplayProgressBar("Faísca", "Preparando arte e sons...", 0.1f);
                PrepareAssets();
                EditorUtility.DisplayProgressBar("Faísca", "Criando animações...", 0.25f);
                BuildAnimators();
                SetupAudioManager();

                EditorUtility.DisplayProgressBar("Faísca", "Montando menus...", 0.4f);
                BuildMenu("MainMenu");
                BuildMenu("GameOver");
                BuildMenu("Vitoria");
                for (int i = 1; i <= 4; i++)
                {
                    EditorUtility.DisplayProgressBar("Faísca", $"Montando Fase {i}...", 0.4f + i * 0.13f);
                    BuildLevel(i);
                }

                UpdateBuildScenes();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            EditorSceneManager.OpenScene($"{SceneDir}/MainMenu.unity");
            EditorUtility.DisplayDialog("Pronto!",
                "Cenas montadas. A cena MainMenu está aberta: aperte Play para jogar.\n\nControles: A/D ou setas para andar, Shift para correr, Espaço para pular, W/S para escalar o cipó, Esc para pausar.",
                "OK");
        }

        // ------------------------------------------------------------------ preparação

        private static bool EnsureTmp()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null) return true;

            var importer = TypeCache.GetTypesDerivedFrom<object>()
                .FirstOrDefault(t => t.FullName == "TMPro.TMP_PackageResourceImporter");
            var method = importer?.GetMethod("ImportResources",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);

            if (method != null)
            {
                method.Invoke(null, new object[] { true, false, false });
                EditorUtility.DisplayDialog("TextMeshPro",
                    "Importei os recursos do TextMeshPro (TMP Essentials). Espere a Unity terminar de carregar e clique de novo em Faísca > Montar todas as cenas.",
                    "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("TextMeshPro",
                    "Falta importar o TextMeshPro. Vá em Window > TextMeshPro > Import TMP Essential Resources, clique em Import e depois rode este menu de novo.",
                    "OK");
            }
            return false;
        }

        private static bool EnsureLayers()
        {
            groundLayer = LayerMask.NameToLayer("Ground");
            playerLayer = LayerMask.NameToLayer("Player");
            enemyLayer = LayerMask.NameToLayer("Enemy");
            if (groundLayer >= 0 && playerLayer >= 0 && enemyLayer >= 0) return true;

            EditorUtility.DisplayDialog("Layers",
                "Crie as layers Ground, Player e Enemy (Edit > Project Settings > Tags and Layers) e rode de novo.", "OK");
            return false;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void PrepareAssets()
        {
            EnsureFolder(PlaceholderDir);
            EnsureFolder(AnimDir);

            // Quadrado branco só para a interface (botões, painéis).
            string sqPath = $"{PlaceholderDir}/Quadrado.png";
            if (!File.Exists(sqPath))
            {
                var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
                tex.SetPixels(Enumerable.Repeat(Color.white, 64).ToArray());
                tex.Apply();
                File.WriteAllBytes(sqPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(sqPath);
            }
            ConfigureSprite(sqPath, 8, SpriteAlignment.Center, false);
            sqr = AssetDatabase.LoadAssetAtPath<Sprite>(sqPath);

            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (p.StartsWith(PlaceholderDir)) continue;
                if (p.Contains("/Player/")) ConfigureSprite(p, 24, SpriteAlignment.BottomCenter, false);
                else if (p.Contains("/Enemies/cinzento")) ConfigureSprite(p, 32, SpriteAlignment.BottomCenter, false);
                else if (p.Contains("/Objects/")) ConfigureSprite(p, 32, SpriteAlignment.BottomCenter, false);
                else if (p.Contains("/Tiles/")) ConfigureSprite(p, 32, SpriteAlignment.Center, true);
                else if (p.Contains("/Backgrounds/")) ConfigureSprite(p, 18, SpriteAlignment.Center, false);
                else ConfigureSprite(p, 32, SpriteAlignment.Center, false);
            }

            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { $"{AudioDir}/Music" }))
            {
                var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                var s = imp.defaultSampleSettings;
                if (s.loadType == AudioClipLoadType.Streaming) continue;
                s.loadType = AudioClipLoadType.Streaming;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
            }

            string matPath = $"{PlaceholderDir}/SemAtrito.physicsMaterial2D";
            noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(matPath);
            if (noFriction == null)
            {
                noFriction = new PhysicsMaterial2D("SemAtrito") { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(noFriction, matPath);
            }
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureSprite(string path, float ppu, SpriteAlignment pivot, bool tiled)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) return;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            bool changed = imp.textureType != TextureImporterType.Sprite
                           || imp.spriteImportMode != SpriteImportMode.Single
                           || !Mathf.Approximately(s.spritePixelsPerUnit, ppu)
                           || s.spriteAlignment != (int)pivot
                           || s.spriteMeshType != (tiled ? SpriteMeshType.FullRect : SpriteMeshType.Tight)
                           || s.filterMode != FilterMode.Point
                           || imp.textureCompression != TextureImporterCompression.Uncompressed;
            if (!changed) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.ReadTextureSettings(s);
            s.spritePixelsPerUnit = ppu;
            s.spriteAlignment = (int)pivot;
            s.spriteMeshType = tiled ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            s.filterMode = FilterMode.Point;
            s.mipmapEnabled = false;
            s.alphaIsTransparency = true;
            s.wrapMode = TextureWrapMode.Clamp;
            imp.SetTextureSettings(s);
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        private static Sprite S(string relPath) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{relPath}.png");

        private static Sprite[] Frames(string folder, string prefix)
        {
            var list = new List<Sprite>();
            for (int i = 0; ; i++)
            {
                var s = S($"{folder}/{prefix}_{i}");
                if (s == null) break;
                list.Add(s);
            }
            if (list.Count == 0) Debug.LogWarning($"[Faísca] Nenhum sprite {folder}/{prefix}_N.png");
            return list.ToArray();
        }

        private static AudioClip A(string relPath) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{relPath}.wav");

        /// <summary>Abre a cena e apaga tudo menos a câmera e a luz global.</summary>
        private static Scene OpenClean(string sceneName, out Camera cam)
        {
            var scene = EditorSceneManager.OpenScene($"{SceneDir}/{sceneName}.unity", OpenSceneMode.Single);
            cam = null;
            foreach (var go in scene.GetRootGameObjects())
            {
                var c = go.GetComponent<Camera>();
                if (c != null && cam == null) { cam = c; continue; }
                if (go.GetComponent("Light2D") != null) continue;
                Object.DestroyImmediate(go);
            }

            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                camGo.transform.position = new Vector3(0, 0, -10);
            }

            var oldFollow = cam.GetComponent<CameraFollow>();
            if (oldFollow != null) Object.DestroyImmediate(oldFollow);
            for (int i = cam.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(cam.transform.GetChild(i).gameObject);
            return scene;
        }

        private static void UpdateBuildScenes()
        {
            string[] names = { "MainMenu", "Fase1", "Fase2", "Fase3", "Fase4", "GameOver", "Vitoria" };
            EditorBuildSettings.scenes = names
                .Select(n => new EditorBuildSettingsScene($"{SceneDir}/{n}.unity", true))
                .ToArray();
        }

        // ------------------------------------------------------------------ animações

        private static AnimationClip Clip(string name, Sprite[] frames, float fps, bool loop)
        {
            string path = $"{AnimDir}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.frameRate = fps;

            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[frames.Length + (loop ? 1 : 0)];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            if (loop) keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[0] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController NewController(string name)
        {
            string path = $"{AnimDir}/{name}.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            return AnimatorController.CreateAnimatorControllerAtPath(path);
        }

        private static AnimatorStateTransition Go(AnimatorState from, AnimatorState to)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = 0f;
            return t;
        }

        private static AnimatorStateTransition GoAny(AnimatorStateMachine sm, AnimatorState to)
        {
            var t = sm.AddAnyStateTransition(to);
            t.hasExitTime = false;
            t.duration = 0f;
            t.canTransitionToSelf = false;
            return t;
        }

        private static RuntimeAnimatorController Loop(string name, Sprite[] frames, float fps)
        {
            var c = NewController(name);
            var st = c.layers[0].stateMachine.AddState("Loop");
            st.motion = Clip(name, frames, fps, true);
            return c;
        }

        private static void BuildAnimators()
        {
            // --- Faísca
            var pc = NewController("Faisca");
            pc.AddParameter("Speed", AnimatorControllerParameterType.Float);
            pc.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            pc.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            pc.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            pc.AddParameter("IsClimbing", AnimatorControllerParameterType.Bool);
            pc.AddParameter("ClimbSpeed", AnimatorControllerParameterType.Float);
            pc.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            pc.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
            var p = pc.parameters;
            foreach (var par in p)
                if (par.name == "IsGrounded") par.defaultBool = true;
                else if (par.name == "ClimbSpeed") par.defaultFloat = 1f;
            pc.parameters = p;

            var sm = pc.layers[0].stateMachine;
            var idle = sm.AddState("Idle", new Vector3(300, 0));
            var walk = sm.AddState("Walk", new Vector3(550, 0));
            var run = sm.AddState("Run", new Vector3(800, 0));
            var jump = sm.AddState("Jump", new Vector3(300, 150));
            var fall = sm.AddState("Fall", new Vector3(550, 150));
            var climb = sm.AddState("Climb", new Vector3(800, 150));
            var hurt = sm.AddState("Hurt", new Vector3(300, 300));
            var death = sm.AddState("Death", new Vector3(550, 300));
            sm.defaultState = idle;

            idle.motion = Clip("Faisca_Idle", Frames("Player", "faisca_idle"), 6, true);
            walk.motion = Clip("Faisca_Walk", Frames("Player", "faisca_walk"), 10, true);
            run.motion = Clip("Faisca_Run", Frames("Player", "faisca_run"), 14, true);
            jump.motion = Clip("Faisca_Jump", Frames("Player", "faisca_jump"), 8, true);
            fall.motion = Clip("Faisca_Fall", Frames("Player", "faisca_fall"), 8, true);
            climb.motion = Clip("Faisca_Climb", Frames("Player", "faisca_climb"), 8, true);
            climb.speedParameter = "ClimbSpeed";
            climb.speedParameterActive = true;
            hurt.motion = Clip("Faisca_Hurt", Frames("Player", "faisca_hurt"), 10, false);
            death.motion = Clip("Faisca_Death", Frames("Player", "faisca_death"), 6, false);

            GoAny(sm, death).AddCondition(AnimatorConditionMode.If, 0, "IsDead");
            GoAny(sm, hurt).AddCondition(AnimatorConditionMode.If, 0, "Hurt");
            GoAny(sm, climb).AddCondition(AnimatorConditionMode.If, 0, "IsClimbing");
            var toJump = GoAny(sm, jump);
            toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            toJump.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VerticalSpeed");
            toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsClimbing");
            toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
            var toFall = GoAny(sm, fall);
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            toFall.AddCondition(AnimatorConditionMode.Less, -0.1f, "VerticalSpeed");
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsClimbing");
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");

            Go(idle, walk).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            Go(walk, idle).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            Go(walk, run).AddCondition(AnimatorConditionMode.If, 0, "IsRunning");
            Go(run, walk).AddCondition(AnimatorConditionMode.IfNot, 0, "IsRunning");
            Go(run, idle).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            Go(jump, idle).AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            Go(fall, idle).AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            Go(climb, idle).AddCondition(AnimatorConditionMode.IfNot, 0, "IsClimbing");
            var hurtBack = hurt.AddTransition(idle);
            hurtBack.hasExitTime = true;
            hurtBack.exitTime = 1f;
            hurtBack.duration = 0f;
            playerCtrl = pc;

            // --- Cinzento (patrulheiro)
            var cc = NewController("Cinzento");
            cc.AddParameter("Speed", AnimatorControllerParameterType.Float);
            cc.AddParameter("Die", AnimatorControllerParameterType.Trigger);
            var csm = cc.layers[0].stateMachine;
            var cw = csm.AddState("Walk");
            cw.motion = Clip("Cinzento_Walk", Frames("Enemies", "cinzento_walk"), 8, true);
            var cd = csm.AddState("Die");
            cd.motion = Clip("Cinzento_Die", Frames("Enemies", "cinzento_die"), 8, false);
            csm.defaultState = cw;
            GoAny(csm, cd).AddCondition(AnimatorConditionMode.If, 0, "Die");
            cinzentoCtrl = cc;

            // --- Fumacento (voador)
            var fc = NewController("Fumacento");
            fc.AddParameter("Speed", AnimatorControllerParameterType.Float);
            fc.AddParameter("Die", AnimatorControllerParameterType.Trigger);
            var fsm = fc.layers[0].stateMachine;
            var ff = fsm.AddState("Fly");
            ff.motion = Clip("Fumacento_Fly", Frames("Enemies", "fumacento_fly"), 10, true);
            var fd = fsm.AddState("Die");
            fd.motion = Clip("Fumacento_Die", Frames("Enemies", "fumacento_die"), 8, false);
            fsm.defaultState = ff;
            GoAny(fsm, fd).AddCondition(AnimatorConditionMode.If, 0, "Die");
            fumacentoCtrl = fc;

            // --- Fogueira (checkpoint)
            var gc = NewController("Fogueira");
            gc.AddParameter("Active", AnimatorControllerParameterType.Bool);
            var gsm = gc.layers[0].stateMachine;
            var off = gsm.AddState("Apagada");
            off.motion = Clip("Fogueira_Apagada", new[] { S("Objects/fogueira_apagada") }, 1, true);
            var on = gsm.AddState("Acesa");
            on.motion = Clip("Fogueira_Acesa", Frames("Objects", "fogueira_acesa"), 8, true);
            gsm.defaultState = off;
            Go(off, on).AddCondition(AnimatorConditionMode.If, 0, "Active");
            fogueiraCtrl = gc;

            brasaCtrl = Loop("Brasa", Frames("Items", "brasa"), 6);
            fragmentoCtrl = Loop("Fragmento", Frames("Items", "fragmento"), 6);
            coracaoCtrl = Loop("Coracao", Frames("Items", "coracao"), 3);
            saidaCtrl = Loop("Saida", Frames("Objects", "saida"), 6);

            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ áudio

        private static void SetupAudioManager()
        {
            const string prefabPath = "Assets/Resources/GameSystems.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var am = root.GetComponent<AudioManager>();
                if (am == null) { Debug.LogWarning("[Faísca] GameSystems sem AudioManager."); return; }

                var entries = new (Sfx id, string file, float vol)[]
                {
                    (Sfx.Jump, "pulo", 0.7f), (Sfx.Land, "aterrissar", 0.5f), (Sfx.Gem, "brasa", 0.6f),
                    (Sfx.Relic, "fragmento", 0.9f), (Sfx.ExtraLife, "vida_extra", 0.9f), (Sfx.Hurt, "dano", 0.9f),
                    (Sfx.Stomp, "pisao", 0.9f), (Sfx.Checkpoint, "checkpoint", 0.8f),
                    (Sfx.LevelComplete, "fase_completa", 0.9f), (Sfx.GameOver, "game_over", 0.9f),
                    (Sfx.UiClick, "clique", 0.6f),
                };

                var so = new SerializedObject(am);
                var arr = so.FindProperty("effects");
                arr.arraySize = entries.Length;
                for (int i = 0; i < entries.Length; i++)
                {
                    var e = arr.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("id").enumValueIndex = (int)entries[i].id;
                    var clips = e.FindPropertyRelative("clips");
                    clips.arraySize = 1;
                    clips.GetArrayElementAtIndex(0).objectReferenceValue = A($"SFX/{entries[i].file}");
                    e.FindPropertyRelative("volume").floatValue = entries[i].vol;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AddMusic(string clip, float volume = 0.5f)
        {
            var go = new GameObject("Musica");
            var lm = go.AddComponent<LevelMusic>();
            SetRef(lm, "music", A($"Music/{clip}"));
            SetFloat(lm, "volume", volume);
        }

        // ------------------------------------------------------------------ menus

        private const string Historia =
            "O último fogo do mundo se apagou e o frio das Cinzas tomou o reino.\n" +
            "Só restou Faísca, uma pequena brasa teimosa.\n" +
            "Atravesse quatro terras, junte os Fragmentos da Chama\n" +
            "e reacenda a Grande Fornalha antes que tudo congele.";

        private static void BuildMenu(string sceneName)
        {
            var scene = OpenClean(sceneName, out var cam);
            cam.transform.position = new Vector3(0, 0, -10);
            cam.backgroundColor = new Color(0.10f, 0.07f, 0.09f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            var canvas = MakeCanvas("Canvas");
            MakeEventSystem();
            var menu = canvas.gameObject.AddComponent<MenuController>();

            var bg = MakeImage(canvas.transform, "Fundo", Color.white);
            bg.sprite = S(sceneName == "GameOver" ? "Backgrounds/fundo_gelo" : "Backgrounds/fundo_menu");
            Stretch(bg.rectTransform);

            TMP_Text finalScore = null;
            if (sceneName == "MainMenu")
            {
                var hero = MakeImage(canvas.transform, "Faisca", Color.white);
                hero.sprite = S("Player/faisca_idle_0");
                hero.preserveAspect = true;
                Place(hero.rectTransform, new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(180, 180));

                MakeText(canvas.transform, "Titulo", "FAÍSCA", 150, new Vector2(0.5f, 0.64f), new Vector2(1400, 180), new Color(1f, 0.6f, 0.15f));
                MakeText(canvas.transform, "Subtitulo", "A Última Brasa", 60, new Vector2(0.5f, 0.54f), new Vector2(1400, 90), Color.white);
                var story = MakeText(canvas.transform, "Historia", Historia, 30, new Vector2(0.5f, 0.42f), new Vector2(1500, 180), new Color(1, 0.92f, 0.8f, 0.9f));
                story.lineSpacing = 10;
                MakeButton(canvas.transform, "Jogar", new Vector2(0.5f, 0.27f), menu.Play);
                MakeButton(canvas.transform, "Sair", new Vector2(0.5f, 0.17f), menu.Quit);
                MakeText(canvas.transform, "Controles",
                    "A/D ou setas: andar   Shift: correr   Espaço: pular   W/S: escalar   Esc: pausar",
                    28, new Vector2(0.5f, 0.06f), new Vector2(1700, 60), new Color(1, 1, 1, 0.7f));
                AddMusic("musica_menu", 0.5f);
            }
            else if (sceneName == "GameOver")
            {
                MakeText(canvas.transform, "Titulo", "A chama se apagou...", 110, new Vector2(0.5f, 0.72f), new Vector2(1600, 160), new Color(0.95f, 0.4f, 0.3f));
                var deadHero = MakeImage(canvas.transform, "Faisca", Color.white);
                deadHero.sprite = S("Player/faisca_death_2");
                deadHero.preserveAspect = true;
                Place(deadHero.rectTransform, new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(140, 140));
                finalScore = MakeText(canvas.transform, "PontuacaoFinal", "Pontos: 0", 46, new Vector2(0.5f, 0.45f), new Vector2(1000, 130), Color.white);
                MakeButton(canvas.transform, "Tentar de novo", new Vector2(0.5f, 0.3f), menu.Retry);
                MakeButton(canvas.transform, "Menu", new Vector2(0.5f, 0.2f), menu.MainMenu);
                AddMusic("musica_menu", 0.35f);
            }
            else
            {
                MakeText(canvas.transform, "Titulo", "Você reacendeu a chama!", 100, new Vector2(0.5f, 0.74f), new Vector2(1700, 160), new Color(1f, 0.7f, 0.2f));
                MakeText(canvas.transform, "Texto", "A Grande Fornalha voltou a arder e o calor tomou o reino de novo.\nObrigado por jogar!",
                    32, new Vector2(0.5f, 0.62f), new Vector2(1500, 110), new Color(1, 0.92f, 0.8f));
                finalScore = MakeText(canvas.transform, "PontuacaoFinal", "Pontos: 0", 46, new Vector2(0.5f, 0.47f), new Vector2(1000, 130), Color.white);
                MakeButton(canvas.transform, "Jogar de novo", new Vector2(0.5f, 0.3f), menu.Play);
                MakeButton(canvas.transform, "Menu", new Vector2(0.5f, 0.2f), menu.MainMenu);
                AddMusic("musica_menu", 0.5f);
            }

            if (finalScore != null) SetRef(menu, "finalScoreText", finalScore);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ------------------------------------------------------------------ fases

        private static readonly string[] LevelNames =
        {
            "Fase 1 - Floresta Cinzenta",
            "Fase 2 - Cavernas de Gelo",
            "Fase 3 - Ruínas Suspensas",
            "Fase 4 - Pico da Fornalha",
        };

        private static readonly string[] LevelHints =
        {
            "As árvores viraram cinza. Siga em frente e encontre os 3 Fragmentos da Chama.",
            "O gelo não perdoa: cuidado com as plataformas que caem.",
            "As ruínas flutuam sobre o vazio. Pule com coragem!",
            "A Grande Fornalha está no topo. Ela só reacende com os 3 Fragmentos.",
        };

        private static readonly string[] Biomes = { "floresta", "gelo", "ruinas", "fornalha" };

        private static readonly Color[] Sky =
        {
            new Color(0.45f, 0.48f, 0.50f),
            new Color(0.10f, 0.14f, 0.26f),
            new Color(0.55f, 0.45f, 0.52f),
            new Color(0.30f, 0.08f, 0.06f),
        };

        private static readonly string[][] Layouts =
        {
            new[] { "start", "flat", "steps*", "enemy", "gap3", "check", "spikes", "vine*", "gap3", "enemy", "high*", "heart", "exit" },
            new[] { "start", "flat", "enemy", "gap3", "moving", "steps*", "check", "flyer", "spikes", "vine*", "falling", "enemy2", "high*", "exit" },
            new[] { "start", "enemy", "gap4", "falling", "flyer", "steps*", "check", "moving", "spikes2", "vine*", "heart", "falling", "flyer", "gap4", "high*", "enemy2", "exit" },
            new[] { "start", "spikes", "gap4", "moving", "enemy2", "falling", "flyer", "check", "steps*", "spikes2", "vine*", "falling", "flyer", "moving", "check", "enemy2", "gap4", "high*", "exit" },
        };

        private static void BuildLevel(int number)
        {
            var scene = OpenClean($"Fase{number}", out var cam);
            int d = number - 1;
            cam.backgroundColor = Sky[d];
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.orthographic = true;
            cam.orthographicSize = 6f;

            // Fundo preso na câmera
            var bgSprite = S($"Backgrounds/fundo_{Biomes[d]}");
            if (bgSprite != null)
            {
                var bg = new GameObject("Fundo");
                bg.transform.SetParent(cam.transform, false);
                bg.transform.localPosition = new Vector3(0, 0, 20);
                bg.transform.localScale = new Vector3(1.25f, 1.1f, 1);
                var sr = bg.AddComponent<SpriteRenderer>();
                sr.sprite = bgSprite;
                sr.sortingOrder = -100;
            }

            var b = new LevelBuilder(Biomes[d], number);
            foreach (var chunk in Layouts[d]) b.Add(chunk);
            b.Finish();

            cam.transform.position = new Vector3(b.PlayerSpawn.x + 4, 3, -10);
            var follow = cam.gameObject.AddComponent<CameraFollow>();
            SetBool(follow, "useBounds", true);
            SetVector2(follow, "minBounds", new Vector2(-1f + 10.7f, 3f));
            SetVector2(follow, "maxBounds", new Vector2(b.EndX - 10.7f, 14f));

            BuildHud(LevelNames[d], LevelHints[d]);
            AddMusic($"musica_fase{number}", 0.45f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private class LevelBuilder
        {
            private readonly string biome;
            private readonly int level;
            private readonly Transform root, items, enemies;
            private readonly Sprite topTile, fillTile, platTile;
            private float x;
            public Vector2 PlayerSpawn;
            public float EndX => x;
            private int relicCount;

            public LevelBuilder(string biome, int level)
            {
                this.biome = biome;
                this.level = level;
                root = new GameObject("Cenario").transform;
                items = new GameObject("Coletaveis").transform;
                enemies = new GameObject("Inimigos").transform;
                topTile = S($"Tiles/{biome}_topo");
                fillTile = S($"Tiles/{biome}_terra");
                platTile = S($"Tiles/{biome}_plataforma");
            }

            public void Add(string chunk)
            {
                bool relic = chunk.EndsWith("*");
                chunk = chunk.TrimEnd('*');
                switch (chunk)
                {
                    case "start":
                        Wall("ParedeInicio", -0.5f);
                        Ground(6);
                        PlayerSpawn = new Vector2(1.5f, 0.7f);
                        x += 6;
                        break;
                    case "flat": Flat(10); break;
                    case "gap3": Gap(3f); break;
                    case "gap4": Gap(4f); break;
                    case "enemy": EnemyChunk(10, 1); break;
                    case "enemy2": EnemyChunk(14, 2); break;
                    case "spikes": SpikesChunk(8, 2); break;
                    case "spikes2": SpikesChunk(10, 3); break;
                    case "steps": Steps(relic); break;
                    case "vine": Vine(relic); break;
                    case "high": High(relic); break;
                    case "check": CheckpointChunk(); break;
                    case "heart": HeartChunk(); break;
                    case "moving": MovingGap(8); break;
                    case "falling": FallingGap(9); break;
                    case "flyer": FlyerChunk(12); break;
                    case "exit": ExitChunk(); break;
                    default: Debug.LogWarning("Trecho desconhecido: " + chunk); break;
                }
            }

            public void Finish()
            {
                var kill = new GameObject("KillZone");
                kill.transform.SetParent(root);
                kill.transform.position = new Vector3(x / 2f, -9f, 0);
                var box = kill.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(x + 40, 4);
                kill.AddComponent<KillZone>();

                BuildPlayer(PlayerSpawn);
            }

            // ---- trechos

            private void Ground(float len)
            {
                var go = new GameObject("Chao");
                go.transform.SetParent(root);
                go.layer = groundLayer;
                go.transform.position = new Vector2(x + len / 2f, -1.5f);
                go.AddComponent<BoxCollider2D>().size = new Vector2(len, 3);
                Tiled(go.transform, "Terra", fillTile, new Vector2(0, -0.3f), new Vector2(len, 2.4f), 0);
                Tiled(go.transform, "Topo", topTile, new Vector2(0, 1.12f), new Vector2(len, 1f), 1);
            }

            private void Wall(string name, float cx)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root);
                go.layer = groundLayer;
                go.transform.position = new Vector2(cx, 8);
                go.AddComponent<BoxCollider2D>().size = new Vector2(1, 22);
                Tiled(go.transform, "Terra", fillTile, Vector2.zero, new Vector2(1, 22), 0);
            }

            private void Flat(float len)
            {
                Ground(len);
                GemRow(x + 2, x + len - 2, 1f);
                x += len;
            }

            private void Gap(float w)
            {
                for (int i = 0; i < 3; i++)
                {
                    float t = (i + 1) / 4f;
                    Gem(new Vector2(x + w * t, 1.5f + Mathf.Sin(t * Mathf.PI) * 1.5f));
                }
                x += w;
            }

            private void EnemyChunk(float len, int count)
            {
                Ground(len);
                for (int i = 0; i < count; i++)
                    Patrol(new Vector2(x + len * (i + 1) / (count + 1), 0.5f), len / (count + 1) - 1f);
                GemRow(x + 2, x + len - 2, 2.5f);
                x += len;
            }

            private void SpikesChunk(float len, float spikeWidth)
            {
                Ground(len);
                Spikes(new Vector2(x + len / 2f, 0), spikeWidth);
                GemRow(x + len / 2f - spikeWidth / 2f, x + len / 2f + spikeWidth / 2f, 2.8f);
                x += len;
            }

            private void Steps(bool relic)
            {
                Ground(12);
                Platform(new Vector2(x + 3, 1.8f), 3);
                Platform(new Vector2(x + 6.5f, 3.6f), 3);
                Platform(new Vector2(x + 10, 5.4f), 2.5f);
                Gem(new Vector2(x + 3, 2.6f));
                Gem(new Vector2(x + 6.5f, 4.4f));
                if (relic) Relic(new Vector2(x + 10, 6.4f));
                x += 12;
            }

            private void Vine(bool relic)
            {
                Ground(9);
                var vine = new GameObject("Cipo");
                vine.transform.SetParent(root);
                vine.transform.position = new Vector2(x + 2, 4f);
                Tiled(vine.transform, "Visual", S("Tiles/cipo"), Vector2.zero, new Vector2(0.5f, 8), -1);
                var col = vine.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1f, 8);
                col.isTrigger = true;
                vine.AddComponent<Climbable>();

                Platform(new Vector2(x + 4.5f, 7f), 3);
                for (int i = 0; i < 4; i++) Gem(new Vector2(x + 2, 1.5f + i * 1.5f));
                if (relic) Relic(new Vector2(x + 5, 8f));
                x += 9;
            }

            private void High(bool relic)
            {
                Ground(9);
                Platform(new Vector2(x + 2.5f, 2.2f), 2.5f);
                Platform(new Vector2(x + 5.5f, 4.4f), 2.5f);
                Gem(new Vector2(x + 2.5f, 3f));
                if (relic) Relic(new Vector2(x + 5.5f, 5.4f));
                x += 9;
            }

            private void CheckpointChunk()
            {
                Ground(5);
                var cp = new GameObject("Fogueira (Checkpoint)");
                cp.transform.SetParent(root);
                cp.transform.position = new Vector2(x + 2.5f, 0f);
                var sr = SpriteObj(cp.transform, S("Objects/fogueira_apagada"), Vector2.zero, -1);
                sr.gameObject.AddComponent<Animator>().runtimeAnimatorController = fogueiraCtrl;
                var col = cp.AddComponent<BoxCollider2D>();
                col.offset = new Vector2(0, 1f);
                col.size = new Vector2(1f, 2f);
                col.isTrigger = true;
                cp.AddComponent<Checkpoint>();
                x += 5;
            }

            private void HeartChunk()
            {
                Ground(5);
                var h = Item("Coracao", new Vector2(x + 2.5f, 1.3f), S("Items/coracao_0"), coracaoCtrl, 0.5f);
                var c = h.GetComponent<Collectible>();
                SetEnum(c, "type", (int)CollectibleType.ExtraLife);
                SetInt(c, "scoreValue", 0);
                x += 5;
            }

            private void MovingGap(float w)
            {
                var go = new GameObject("PlataformaMovel");
                go.transform.SetParent(root);
                go.layer = groundLayer;
                go.transform.position = new Vector3(x + 1.5f, -0.25f, 0);
                Tiled(go.transform, "Visual", S("Tiles/plataforma_movel"), Vector2.zero, new Vector2(3, 0.5f), 0);
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                go.AddComponent<BoxCollider2D>().size = new Vector2(3, 0.5f);
                var mp = go.AddComponent<MovingPlatform>();

                var a = new GameObject("PontoA").transform;
                a.SetParent(root);
                a.position = go.transform.position;
                var b = new GameObject("PontoB").transform;
                b.SetParent(root);
                b.position = new Vector3(x + w - 1.5f, -0.25f, 0);
                SetRef(mp, "pointA", a);
                SetRef(mp, "pointB", b);

                Gem(new Vector2(x + w / 2f, 1.5f));
                x += w;
            }

            private void FallingGap(float w)
            {
                for (float px = x + 1.5f; px < x + w - 1f; px += 3f)
                {
                    var go = new GameObject("PlataformaQueCai");
                    go.transform.SetParent(root);
                    go.layer = groundLayer;
                    go.transform.position = new Vector3(px, -0.25f, 0);
                    Tiled(go.transform, "Visual", S("Tiles/plataforma_cai"), Vector2.zero, new Vector2(2, 0.5f), 0);
                    var rb = go.AddComponent<Rigidbody2D>();
                    rb.bodyType = RigidbodyType2D.Kinematic;
                    go.AddComponent<BoxCollider2D>().size = new Vector2(2, 0.5f);
                    go.AddComponent<FallingPlatform>();
                    Gem(new Vector2(px, 1f));
                }
                x += w;
            }

            private void FlyerChunk(float len)
            {
                Ground(len);
                var go = new GameObject("Fumacento (voador)");
                go.transform.SetParent(enemies);
                go.layer = enemyLayer;
                go.transform.position = new Vector3(x + 3, 2.6f, 0);
                var sr = SpriteObj(go.transform, S("Enemies/fumacento_fly_0"), Vector2.zero, 4);
                sr.gameObject.AddComponent<Animator>().runtimeAnimatorController = fumacentoCtrl;
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                go.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 0.55f);
                go.AddComponent<Enemy>();
                var fl = go.AddComponent<EnemyFlyer>();

                var p1 = new GameObject("Waypoint1").transform;
                p1.SetParent(enemies);
                p1.position = go.transform.position;
                var p2 = new GameObject("Waypoint2").transform;
                p2.SetParent(enemies);
                p2.position = new Vector3(x + len - 3, 2.6f, 0);
                SetArray(fl, "waypoints", new Object[] { p1, p2 });
                SetFloat(fl, "speed", 2f + level * 0.4f);

                GemRow(x + 2, x + len - 2, 1f);
                x += len;
            }

            private void ExitChunk()
            {
                Ground(10);
                var exit = new GameObject("Saida (Grande Fornalha)");
                exit.transform.SetParent(root);
                exit.transform.position = new Vector2(x + 6, 0f);
                var sr = SpriteObj(exit.transform, S("Objects/saida_0"), Vector2.zero, -1);
                sr.gameObject.AddComponent<Animator>().runtimeAnimatorController = saidaCtrl;
                var col = exit.AddComponent<BoxCollider2D>();
                col.offset = new Vector2(0, 1.25f);
                col.size = new Vector2(1.2f, 2.5f);
                col.isTrigger = true;
                var le = exit.AddComponent<LevelExit>();
                if (level == 4) SetInt(le, "requiredRelics", 3);

                Wall("ParedeFim", x + 9.5f);
                x += 10;
            }

            // ---- peças

            private void Platform(Vector2 top, float width)
            {
                var go = new GameObject("Plataforma");
                go.transform.SetParent(root);
                go.layer = groundLayer;
                go.transform.position = new Vector2(top.x, top.y - 0.25f);
                go.AddComponent<BoxCollider2D>().size = new Vector2(width, 0.5f);
                Tiled(go.transform, "Visual", platTile, Vector2.zero, new Vector2(width, 0.5f), 0);
            }

            private void Spikes(Vector2 basePos, float width)
            {
                var go = new GameObject("Espinhos");
                go.transform.SetParent(root);
                go.transform.position = new Vector3(basePos.x, basePos.y + 0.25f, 0);
                Tiled(go.transform, "Visual", S("Tiles/espinhos"), Vector2.zero, new Vector2(width, 0.5f), 2);
                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(width - 0.1f, 0.45f);
                col.isTrigger = true;
                go.AddComponent<Hazard>();
            }

            private void Patrol(Vector2 pos, float range)
            {
                var go = new GameObject("Cinzento (patrulheiro)");
                go.transform.SetParent(enemies);
                go.layer = enemyLayer;
                go.transform.position = pos;
                var sr = SpriteObj(go.transform, S("Enemies/cinzento_walk_0"), new Vector2(0, -0.45f), 4);
                sr.gameObject.AddComponent<Animator>().runtimeAnimatorController = cinzentoCtrl;
                var rb = go.AddComponent<Rigidbody2D>();
                rb.gravityScale = 3;
                rb.freezeRotation = true;
                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.8f, 0.85f);
                col.offset = new Vector2(0, -0.02f);
                col.sharedMaterial = noFriction;
                go.AddComponent<Enemy>();
                var patrol = go.AddComponent<EnemyPatrol>();

                var edge = new GameObject("EdgeCheck").transform;
                edge.SetParent(go.transform, false);
                edge.localPosition = new Vector3(0.5f, -0.4f, 0);
                SetRef(patrol, "edgeCheck", edge);
                SetLayerMask(patrol, "groundLayer", 1 << groundLayer);
                SetFloat(patrol, "speed", 1.5f + level * 0.4f);
                SetFloat(patrol, "patrolRange", range);
            }

            private void GemRow(float from, float to, float y)
            {
                for (float gx = from; gx <= to + 0.01f; gx += 1.5f) Gem(new Vector2(gx, y));
            }

            private void Gem(Vector2 pos)
            {
                var g = Item("Brasa", pos, S("Items/brasa_0"), brasaCtrl, 0.45f);
                SetInt(g.GetComponent<Collectible>(), "scoreValue", 10);
            }

            private void Relic(Vector2 pos)
            {
                relicCount++;
                var r = Item($"Fragmento da Chama {relicCount}", pos, S("Items/fragmento_0"), fragmentoCtrl, 0.7f);
                var c = r.GetComponent<Collectible>();
                SetEnum(c, "type", (int)CollectibleType.Relic);
                SetInt(c, "scoreValue", 500);
            }

            private GameObject Item(string name, Vector2 pos, Sprite sprite, RuntimeAnimatorController ctrl, float size)
            {
                var go = new GameObject(name);
                go.transform.SetParent(items);
                go.transform.position = pos;
                var sr = SpriteObj(go.transform, sprite, Vector2.zero, 3);
                if (ctrl != null) sr.gameObject.AddComponent<Animator>().runtimeAnimatorController = ctrl;
                var col = go.AddComponent<CircleCollider2D>();
                col.radius = size / 2f;
                col.isTrigger = true;
                go.AddComponent<Collectible>();
                return go;
            }
        }

        // ------------------------------------------------------------------ jogador

        private static void BuildPlayer(Vector2 pos)
        {
            var go = new GameObject("Player") { tag = "Player" };
            go.layer = playerLayer;
            go.transform.position = pos;

            var sr = SpriteObj(go.transform, S("Player/faisca_idle_0"), new Vector2(0, -0.6f), 10);
            sr.gameObject.AddComponent<Animator>().runtimeAnimatorController = playerCtrl;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.65f, 1.2f);
            col.sharedMaterial = noFriction;

            var gc = new GameObject("GroundCheck").transform;
            gc.SetParent(go.transform, false);
            gc.localPosition = new Vector3(0, -0.62f, 0);

            var pc = go.AddComponent<PlayerController>();
            SetRef(pc, "groundCheck", gc);
            SetVector2(pc, "groundCheckSize", new Vector2(0.55f, 0.12f));
            SetLayerMask(pc, "groundLayer", 1 << groundLayer);
            go.AddComponent<PlayerHealth>();
        }

        // ------------------------------------------------------------------ HUD

        private static void BuildHud(string levelName, string hint)
        {
            var canvas = MakeCanvas("HUD");
            MakeEventSystem();
            var t = canvas.transform;

            var lives = HudItem(t, "Vidas", S("Items/coracao_0"), 0, "x 3");
            var gems = HudItem(t, "Brasas", S("Items/brasa_0"), 1, "x 0");
            var relics = HudItem(t, "Fragmentos", S("Items/fragmento_0"), 2, "0/3");

            var score = MakeText(t, "Pontos", "000000", 56, new Vector2(1, 1), new Vector2(400, 80), Color.white);
            score.rectTransform.pivot = new Vector2(1, 1);
            score.rectTransform.anchoredPosition = new Vector2(-40, -30);
            score.alignment = TextAlignmentOptions.Right;

            var title = MakeText(t, "NomeDaFase", levelName, 80, new Vector2(0.5f, 0.72f), new Vector2(1700, 200), Color.white);

            var hud = canvas.gameObject.AddComponent<HUDController>();
            SetRef(hud, "livesText", lives);
            SetRef(hud, "gemsText", gems);
            SetRef(hud, "relicsText", relics);
            SetRef(hud, "scoreText", score);
            SetRef(hud, "levelNameText", title);
            SetString(hud, "levelName", $"{levelName}\n<size=45%><color=#FFE2B0>{hint}</color></size>");
            SetFloat(hud, "levelNameDuration", 4f);

            var pauseMenu = canvas.gameObject.AddComponent<PauseMenu>();
            var panel = MakeImage(t, "PainelPausa", new Color(0, 0, 0, 0.7f));
            Stretch(panel.rectTransform);
            MakeText(panel.transform, "Titulo", "PAUSADO", 100, new Vector2(0.5f, 0.72f), new Vector2(1000, 150), Color.white);
            MakeButton(panel.transform, "Continuar", new Vector2(0.5f, 0.52f), pauseMenu.Resume);
            MakeButton(panel.transform, "Reiniciar", new Vector2(0.5f, 0.42f), pauseMenu.RestartLevel);
            MakeButton(panel.transform, "Menu", new Vector2(0.5f, 0.32f), pauseMenu.GoToMainMenu);
            SetRef(pauseMenu, "pausePanel", panel.gameObject);
            panel.gameObject.SetActive(false);
        }

        private static TMP_Text HudItem(Transform parent, string name, Sprite iconSprite, int row, string initial)
        {
            float y = -35 - row * 75;
            var icon = MakeImage(parent, "Icone" + name, Color.white);
            icon.sprite = iconSprite;
            icon.preserveAspect = true;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0, 1);
            icon.rectTransform.pivot = new Vector2(0, 1);
            icon.rectTransform.sizeDelta = new Vector2(60, 60);
            icon.rectTransform.anchoredPosition = new Vector2(35, y);

            var txt = MakeText(parent, name, initial, 50, new Vector2(0, 1), new Vector2(300, 60), Color.white);
            txt.rectTransform.pivot = new Vector2(0, 1);
            txt.rectTransform.anchoredPosition = new Vector2(110, y);
            txt.alignment = TextAlignmentOptions.Left;
            return txt;
        }

        // ------------------------------------------------------------------ utilidades de UI

        private static Canvas MakeCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void MakeEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private static Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.sprite = sqr;
            return img;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI MakeText(Transform parent, string name, string content, float size, Vector2 anchor, Vector2 box, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            Place(t.rectTransform, anchor, Vector2.zero, box);
            return t;
        }

        private static void MakeButton(Transform parent, string label, Vector2 anchor, UnityAction action)
        {
            var img = MakeImage(parent, "Botao " + label, new Color(0.95f, 0.5f, 0.12f));
            Place(img.rectTransform, anchor, Vector2.zero, new Vector2(460, 85));
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.85f, 0.6f);
            colors.pressedColor = new Color(0.7f, 0.35f, 0.1f);
            btn.colors = colors;
            UnityEventTools.AddPersistentListener(btn.onClick, action);

            var txt = MakeText(img.transform, "Texto", label, 42, new Vector2(0.5f, 0.5f), new Vector2(460, 85), new Color(0.15f, 0.07f, 0.03f));
            txt.fontStyle = FontStyles.Bold;
        }

        // ------------------------------------------------------------------ utilidades de cena

        private static SpriteRenderer SpriteObj(Transform parent, Sprite sprite, Vector2 localPos, int order)
        {
            var v = new GameObject("Visual").transform;
            v.SetParent(parent, false);
            v.localPosition = localPos;
            var sr = v.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Sprite repetido (Tiled) no tamanho pedido, sem mudar a escala do objeto.</summary>
        private static SpriteRenderer Tiled(Transform parent, string name, Sprite sprite, Vector2 localPos, Vector2 size, int order)
        {
            var v = new GameObject(name).transform;
            v.SetParent(parent, false);
            v.localPosition = localPos;
            var sr = v.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = size;
            sr.sortingOrder = order;
            return sr;
        }

        private static void Edit(Object target, string field, Action<SerializedProperty> apply)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null)
            {
                Debug.LogWarning($"[Faísca] Campo '{field}' não encontrado em {target.GetType().Name}");
                return;
            }
            apply(p);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRef(Object t, string f, Object v) => Edit(t, f, p => p.objectReferenceValue = v);
        private static void SetInt(Object t, string f, int v) => Edit(t, f, p => p.intValue = v);
        private static void SetFloat(Object t, string f, float v) => Edit(t, f, p => p.floatValue = v);
        private static void SetBool(Object t, string f, bool v) => Edit(t, f, p => p.boolValue = v);
        private static void SetString(Object t, string f, string v) => Edit(t, f, p => p.stringValue = v);
        private static void SetEnum(Object t, string f, int v) => Edit(t, f, p => p.enumValueIndex = v);
        private static void SetVector2(Object t, string f, Vector2 v) => Edit(t, f, p => p.vector2Value = v);
        private static void SetLayerMask(Object t, string f, int v) => Edit(t, f, p => p.intValue = v);

        private static void SetArray(Object t, string f, Object[] values) => Edit(t, f, p =>
        {
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });
    }
}
#endif
