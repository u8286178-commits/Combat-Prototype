using System.Collections.Generic;
using System.IO;
using System.Linq;
using CombatPrototype.Combat;
using CombatPrototype.Core;
using CombatPrototype.Enemies;
using CombatPrototype.HealthSystem;
using CombatPrototype.Player;
using CombatPrototype.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace CombatPrototype.EditorTools
{
    public static class CombatPrototypeBuilder
    {
        private const string Root = "Assets/_Project";
        private const string CharactersDir = Root + "/Art/Characters";
        private const string CharacterFbx = CharactersDir + "/Character.fbx";
        private const string ControllerPath = CharactersDir + "/CombatCharacter.controller";
        private const float WallHeight = 4f;
        private const string PlayerPrefabPath = Root + "/Prefabs/Player/Player.prefab";
        private const string EnemyPrefabPath = Root + "/Prefabs/Enemies/Enemy.prefab";
        private const string HitSparkPrefabPath = Root + "/Prefabs/FX/FX_HitSpark.prefab";
        private const string VolumeProfilePath = Root + "/Settings/CombatVolumeProfile.asset";
        private const string ScenePath = Root + "/Scenes/Arena.unity";

        private static readonly string[] LoopingClips = { "Idle", "Walk", "Run" };
        private static readonly string[] ActionClips = { "Attack1", "Attack2", "Attack3", "Dodge", "Jump", "Hit" };
        private const string DeathClip = "Death";

        private static Font uiFont;
        private static Dictionary<string, Material> materials;

        private struct CharacterLook
        {
            public Material Body;
            public Material Joints;
            public Material Blade;
            public Material Trail;
        }

        [MenuItem("Tools/Combat Prototype/Build Arena Scene")]
        public static void Execute()
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            CreateFolders();
            materials = CreateMaterials();
            AnimatorController controller = SetupCharacterAnimation();
            GameObject hitSpark = BuildHitSparkPrefab();

            GameObject playerPrefab = BuildPlayerPrefab(controller, hitSpark);
            GameObject enemyPrefab = BuildEnemyPrefab(controller, hitSpark);
            BuildScene(playerPrefab, enemyPrefab);

            Debug.Log(controller != null
                ? "[CombatPrototype] Arena built with Mixamo characters: " + ScenePath
                : "[CombatPrototype] Arena built with placeholder characters (no " + CharacterFbx + "): " + ScenePath);
        }

        private static void CreateFolders()
        {
            string[] folders =
            {
                "Art/Characters", "Art/Textures", "Audio", "Materials", "Prefabs/Player", "Prefabs/Enemies", "Prefabs/FX", "Scenes",
                "Scripts/Player", "Scripts/Combat", "Scripts/Enemies", "Scripts/Health", "Scripts/UI", "Scripts/Core", "Settings"
            };

            foreach (string folder in folders)
            {
                EnsureFolder(Root + "/" + folder);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        // ---------- Textures & materials ----------

        private static Dictionary<string, Material> CreateMaterials()
        {
            Texture2D grid = CreateTexture("T_Grid", 256, (x, y) =>
            {
                bool major = x < 3 || y < 3;
                bool minor = x % 64 < 1 || y % 64 < 1;
                float value = major ? 1f : minor ? 0.93f : 0.8f;
                return new Color(value, value, value, 1f);
            });

            Texture2D softDot = CreateTexture("T_SoftDot", 64, (x, y) =>
            {
                float dx = (x + 0.5f) / 32f - 1f;
                float dy = (y + 0.5f) / 32f - 1f;
                float alpha = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                return new Color(1f, 1f, 1f, alpha * alpha);
            });

            var result = new Dictionary<string, Material>
            {
                ["M_Ground"] = CreateLit("M_Ground", new Color(0.32f, 0.55f, 0.85f), grid, new Vector2(16f, 16f), 0.35f),
                ["M_Wall"] = CreateLit("M_Wall", new Color(0.86f, 0.88f, 0.9f), grid, new Vector2(4f, 1f), 0.2f),
                ["M_Obstacle"] = CreateLit("M_Obstacle", new Color(0.42f, 0.43f, 0.45f), null, Vector2.one, 0.45f),
                ["M_Crate"] = CreateLit("M_Crate", new Color(0.93f, 0.55f, 0.3f), grid, Vector2.one, 0.2f),
                ["M_PlayerBody"] = CreateLit("M_PlayerBody", new Color(0.25f, 0.62f, 0.78f), null, Vector2.one, 0.45f),
                ["M_PlayerJoints"] = CreateLit("M_PlayerJoints", new Color(0.12f, 0.2f, 0.26f), null, Vector2.one, 0.5f),
                ["M_EnemyBody"] = CreateLit("M_EnemyBody", new Color(0.06f, 0.06f, 0.07f), null, Vector2.one, 0.6f),
                ["M_EnemyJoints"] = CreateLit("M_EnemyJoints", new Color(0.85f, 0.08f, 0.06f), null, Vector2.one, 0.5f),
                ["M_Blade"] = CreateLit("M_Blade", new Color(0.85f, 0.86f, 0.9f), null, Vector2.one, 0.85f, 0.9f),
                ["M_EnemyBlade"] = CreateLit("M_EnemyBlade", new Color(0.2f, 0.18f, 0.18f), null, Vector2.one, 0.8f, 0.9f),
                ["M_Grip"] = CreateLit("M_Grip", new Color(0.25f, 0.18f, 0.12f), null, Vector2.one, 0.3f),
                ["M_TrailPlayer"] = CreateAdditive("M_TrailPlayer", new Color(4f, 2.4f, 0.8f), softDot),
                ["M_TrailEnemy"] = CreateAdditive("M_TrailEnemy", new Color(4f, 0.35f, 0.25f), softDot),
                ["M_Spark"] = CreateAdditive("M_Spark", new Color(4f, 2.2f, 0.7f), softDot)
            };

            AssetDatabase.SaveAssets();
            return result;
        }

        private static Texture2D CreateTexture(string name, int size, System.Func<int, int, Color> pixel)
        {
            string path = $"{Root}/Art/Textures/{name}.png";
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    texture.SetPixel(x, y, pixel(x, y));
                }
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 8;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material LoadOrCreateMaterial(string name, string shaderName)
        {
            string path = $"{Root}/Materials/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            return material;
        }

        private static Material CreateLit(string name, Color color, Texture texture, Vector2 tiling, float smoothness, float metallic = 0f)
        {
            Material material = LoadOrCreateMaterial(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CreateAdditive(string name, Color hdrColor, Texture texture)
        {
            Material material = LoadOrCreateMaterial(name, "Universal Render Pipeline/Particles/Unlit");
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetColor("_BaseColor", hdrColor);
            material.SetTexture("_BaseMap", texture);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------- Mixamo animation setup ----------

        private static AnimatorController SetupCharacterAnimation()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFbx) == null)
            {
                return null;
            }

            var characterImporter = (ModelImporter)AssetImporter.GetAtPath(CharacterFbx);
            characterImporter.animationType = ModelImporterAnimationType.Human;
            characterImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            characterImporter.importAnimation = false;
            characterImporter.SaveAndReimport();

            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(CharacterFbx).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isHuman)
            {
                Debug.LogError("[CombatPrototype] Character.fbx did not produce a valid Humanoid avatar.");
                return null;
            }

            var clips = new Dictionary<string, AnimationClip>();
            foreach (string clipName in LoopingClips.Concat(ActionClips).Append(DeathClip))
            {
                AnimationClip clip = ImportClip(clipName, avatar, LoopingClips.Contains(clipName));
                if (clip != null)
                {
                    clips[clipName] = clip;
                }
                else
                {
                    Debug.LogWarning($"[CombatPrototype] Missing animation {CharactersDir}/{clipName}.fbx");
                }
            }

            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("ActionSpeed", AnimatorControllerParameterType.Float);
            AnimatorControllerParameter[] parameters = controller.parameters;
            parameters[1].defaultFloat = 1f;
            controller.parameters = parameters;

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState locomotion = controller.CreateBlendTreeInController(CharacterAnimator.Locomotion, out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            AddBlendChild(tree, clips, "Idle", 0f);
            AddBlendChild(tree, clips, "Walk", 0.55f);
            AddBlendChild(tree, clips, "Run", 1f);
            stateMachine.defaultState = locomotion;

            foreach (string actionName in ActionClips)
            {
                if (!clips.TryGetValue(actionName, out AnimationClip clip))
                {
                    continue;
                }

                AnimatorState state = stateMachine.AddState(actionName);
                state.motion = clip;
                state.speedParameter = "ActionSpeed";
                state.speedParameterActive = true;

                AnimatorStateTransition toLocomotion = state.AddTransition(locomotion);
                toLocomotion.hasExitTime = true;
                toLocomotion.exitTime = 0.85f;
                toLocomotion.duration = 0.15f;
                toLocomotion.hasFixedDuration = true;
            }

            if (clips.TryGetValue(DeathClip, out AnimationClip deathClip))
            {
                stateMachine.AddState(DeathClip).motion = deathClip;
            }

            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimationClip ImportClip(string clipName, Avatar avatar, bool loop)
        {
            string path = $"{CharactersDir}/{clipName}.fbx";
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
            {
                return null;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;
            importer.importAnimation = true;
            importer.SaveAndReimport();

            ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
            if (defaults.Length == 0)
            {
                return null;
            }

            ModelImporterClipAnimation clip = defaults[0];
            clip.name = clipName;
            clip.loopTime = loop;
            clip.loopPose = loop;
            clip.lockRootRotation = true;
            clip.keepOriginalOrientation = true;
            clip.lockRootHeightY = true;
            clip.keepOriginalPositionY = true;
            clip.lockRootPositionXZ = false;
            clip.keepOriginalPositionXZ = false;
            importer.clipAnimations = new[] { clip };
            importer.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == clipName);
        }

        private static void AddBlendChild(BlendTree tree, Dictionary<string, AnimationClip> clips, string clipName, float threshold)
        {
            if (clips.TryGetValue(clipName, out AnimationClip clip))
            {
                tree.AddChild(clip, threshold);
            }
        }

        // ---------- FX ----------

        private static GameObject BuildHitSparkPrefab()
        {
            var root = new GameObject("FX_HitSpark");
            ParticleSystem sparks = root.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = sparks.main;
            main.duration = 0.4f;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 10f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.startColor = new Color(1f, 0.85f, 0.45f);
            main.gravityModifier = 1.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.maxParticles = 64;

            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });

            ParticleSystem.ShapeModule shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 45f;
            shape.radius = 0.05f;

            ParticleSystem.ColorOverLifetimeModule color = sparks.colorOverLifetime;
            color.enabled = true;
            color.color = FadeGradient();

            var sparkRenderer = root.GetComponent<ParticleSystemRenderer>();
            sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            sparkRenderer.velocityScale = 0.04f;
            sparkRenderer.lengthScale = 2f;
            sparkRenderer.sharedMaterial = materials["M_Spark"];

            var flashObject = new GameObject("Flash");
            flashObject.transform.SetParent(root.transform, false);
            ParticleSystem flash = flashObject.AddComponent<ParticleSystem>();
            flash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule flashMain = flash.main;
            flashMain.duration = 0.2f;
            flashMain.loop = false;
            flashMain.startLifetime = 0.1f;
            flashMain.startSpeed = 0f;
            flashMain.startSize = 1.1f;
            flashMain.startColor = new Color(1f, 0.9f, 0.6f);
            ParticleSystem.EmissionModule flashEmission = flash.emission;
            flashEmission.rateOverTime = 0f;
            flashEmission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            ParticleSystem.ShapeModule flashShape = flash.shape;
            flashShape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule flashColor = flash.colorOverLifetime;
            flashColor.enabled = true;
            flashColor.color = FadeGradient();
            flashObject.GetComponent<ParticleSystemRenderer>().sharedMaterial = materials["M_Spark"];

            return SavePrefab(root, HitSparkPrefabPath);
        }

        private static Gradient FadeGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        // ---------- Characters ----------

        private static GameObject BuildPlayerPrefab(AnimatorController controller, GameObject hitSpark)
        {
            var root = new GameObject("Player");

            CharacterController characterController = root.AddComponent<CharacterController>();
            characterController.center = new Vector3(0f, 0.95f, 0f);
            characterController.height = 1.9f;
            characterController.radius = 0.35f;
            characterController.stepOffset = 0.3f;

            Health health = root.AddComponent<Health>();
            Set(health, "team", (int)Team.Player);
            Set(health, "maxHealth", 100f);

            root.AddComponent<PlayerInputHandler>();
            MeleeAttack melee = root.AddComponent<MeleeAttack>();
            PlayerController playerController = root.AddComponent<PlayerController>();
            root.AddComponent<PlayerCombat>();
            root.AddComponent<CharacterAnimator>();
            root.AddComponent<PlayerAnimationDriver>();
            root.AddComponent<PlayerCombatFeedback>();
            root.AddComponent<DamageFlash>();
            HitEffectSpawner spawner = root.AddComponent<HitEffectSpawner>();
            Set(spawner, "hitEffectPrefab", hitSpark);

            var look = new CharacterLook
            {
                Body = materials["M_PlayerBody"],
                Joints = materials["M_PlayerJoints"],
                Blade = materials["M_Blade"],
                Trail = materials["M_TrailPlayer"]
            };

            Transform model = BuildCharacterModel(root.transform, controller, look, out Transform weaponPivot, out TrailRenderer trail);
            WeaponTrail weaponTrail = root.AddComponent<WeaponTrail>();
            Set(weaponTrail, "trail", trail);
            AddSwingVisualIfPlaceholder(root, controller, weaponPivot, true);

            Transform attackOrigin = CreateEmpty("AttackOrigin", root.transform, new Vector3(0f, 1f, 0f));
            Set(melee, "attackOrigin", attackOrigin);
            Set(playerController, "model", model);

            return SavePrefab(root, PlayerPrefabPath);
        }

        private static GameObject BuildEnemyPrefab(AnimatorController controller, GameObject hitSpark)
        {
            var root = new GameObject("Enemy");

            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.9f;
            agent.speed = 2f;
            agent.angularSpeed = 720f;
            agent.acceleration = 25f;

            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.95f, 0f);
            capsule.height = 1.9f;
            capsule.radius = 0.4f;

            Health health = root.AddComponent<Health>();
            Set(health, "team", (int)Team.Enemy);
            Set(health, "maxHealth", 60f);

            root.AddComponent<EnemySensor>();
            MeleeAttack melee = root.AddComponent<MeleeAttack>();
            EnemyController enemyController = root.AddComponent<EnemyController>();
            root.AddComponent<CharacterAnimator>();
            root.AddComponent<EnemyAnimationDriver>();
            root.AddComponent<DamageFlash>();
            HitEffectSpawner spawner = root.AddComponent<HitEffectSpawner>();
            Set(spawner, "hitEffectPrefab", hitSpark);

            var look = new CharacterLook
            {
                Body = materials["M_EnemyBody"],
                Joints = materials["M_EnemyJoints"],
                Blade = materials["M_EnemyBlade"],
                Trail = materials["M_TrailEnemy"]
            };

            Transform model = BuildCharacterModel(root.transform, controller, look, out Transform weaponPivot, out TrailRenderer trail);
            WeaponTrail weaponTrail = root.AddComponent<WeaponTrail>();
            Set(weaponTrail, "trail", trail);
            AddSwingVisualIfPlaceholder(root, controller, weaponPivot, false);

            Transform attackOrigin = CreateEmpty("AttackOrigin", root.transform, new Vector3(0f, 1f, 0f));
            Set(melee, "attackOrigin", attackOrigin);
            Set(enemyController, "model", model);

            BuildWorldHealthBar(root.transform, health);
            return SavePrefab(root, EnemyPrefabPath);
        }

        private static Transform BuildCharacterModel(Transform root, AnimatorController controller, CharacterLook look, out Transform weaponPivot, out TrailRenderer trail)
        {
            if (controller != null)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFbx);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;

                Animator animator = model.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = model.AddComponent<Animator>();
                }

                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                foreach (SkinnedMeshRenderer skinned in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    Material[] shared = skinned.sharedMaterials;
                    for (int i = 0; i < shared.Length; i++)
                    {
                        string materialName = shared[i] != null ? shared[i].name : string.Empty;
                        bool isJoint = skinned.name.ToLower().Contains("joint") || materialName.ToLower().Contains("joint");
                        shared[i] = isJoint ? look.Joints : look.Body;
                    }

                    skinned.sharedMaterials = shared;
                    skinned.updateWhenOffscreen = true;
                }

                Transform hand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
                if (hand == null)
                {
                    hand = FindDeep(model.transform, "RightHand");
                }

                weaponPivot = CreateEmpty("WeaponSocket", hand != null ? hand : model.transform, Vector3.zero);
                weaponPivot.localScale = hand != null ? InverseLossyScale(hand) : Vector3.one;
                weaponPivot.localPosition = hand != null ? hand.InverseTransformVector(Vector3.zero) : Vector3.zero;
                Transform swordAlign = CreateEmpty("SwordAlign", weaponPivot, new Vector3(0f, 0.08f, 0.03f));
                trail = BuildSword(swordAlign, look);
                return model.transform;
            }

            Transform placeholder = CreateEmpty("Model", root, new Vector3(0f, 0.95f, 0f));
            CreatePrimitive(PrimitiveType.Capsule, "Body", placeholder, Vector3.zero, new Vector3(0.7f, 0.95f, 0.7f), look.Body);
            CreatePrimitive(PrimitiveType.Cube, "Visor", placeholder, new Vector3(0f, 0.5f, 0.3f), new Vector3(0.45f, 0.12f, 0.15f), look.Joints);
            weaponPivot = CreateEmpty("WeaponPivot", placeholder, new Vector3(0.42f, 0.1f, 0.1f));
            weaponPivot.localRotation = Quaternion.Euler(105f, 0f, 0f);
            Transform placeholderAlign = CreateEmpty("SwordAlign", weaponPivot, Vector3.zero);
            trail = BuildSword(placeholderAlign, look);
            return placeholder;
        }

        private static TrailRenderer BuildSword(Transform socket, CharacterLook look)
        {
            Transform sword = CreateEmpty("Sword", socket, Vector3.zero);
            CreatePrimitive(PrimitiveType.Cube, "Grip", sword, Vector3.zero, new Vector3(0.035f, 0.18f, 0.035f), materials["M_Grip"]);
            CreatePrimitive(PrimitiveType.Cube, "Guard", sword, new Vector3(0f, 0.1f, 0f), new Vector3(0.22f, 0.03f, 0.05f), materials["M_Grip"]);
            CreatePrimitive(PrimitiveType.Cube, "Blade", sword, new Vector3(0f, 0.6f, 0f), new Vector3(0.07f, 0.95f, 0.015f), look.Blade);

            Transform trailPoint = CreateEmpty("Trail", sword, new Vector3(0f, 0.7f, 0f));
            TrailRenderer trail = trailPoint.gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.16f;
            trail.minVertexDistance = 0.02f;
            trail.widthMultiplier = 0.75f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f));
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            trail.sharedMaterial = look.Trail;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;
            return trail;
        }

        private static void AddSwingVisualIfPlaceholder(GameObject root, AnimatorController controller, Transform weaponPivot, bool alternate)
        {
            if (controller != null)
            {
                return;
            }

            WeaponSwingVisual swing = root.AddComponent<WeaponSwingVisual>();
            Set(swing, "weaponPivot", weaponPivot);
            Set(swing, "alternateSides", alternate);
            if (!alternate)
            {
                Set(swing, "windupAngle", -100f);
                Set(swing, "swingAngle", 60f);
            }
        }

        private static void BuildWorldHealthBar(Transform parent, Health health)
        {
            var canvasObject = new GameObject("HealthBar", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(parent, false);
            var canvasRect = (RectTransform)canvasObject.transform;
            canvasRect.localPosition = new Vector3(0f, 2.25f, 0f);
            canvasRect.sizeDelta = new Vector2(100f, 10f);
            canvasRect.localScale = Vector3.one * 0.01f;
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            CreateImage("Background", canvasRect, new Color(0f, 0f, 0f, 0.75f));
            RectTransform delayed = CreateImage("DelayedFill", canvasRect, new Color(1f, 0.85f, 0.3f));
            RectTransform fill = CreateImage("Fill", canvasRect, new Color(0.9f, 0.15f, 0.15f));

            Text label = CreateText("StateLabel", canvasRect, "Patrol", 18, TextAnchor.LowerCenter, Color.white);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = new Vector2(0.5f, 1f);
            labelRect.anchorMax = new Vector2(0.5f, 1f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.sizeDelta = new Vector2(200f, 28f);
            labelRect.anchoredPosition = new Vector2(0f, 2f);
            label.gameObject.AddComponent<EnemyStateLabel>();

            HealthBarUI bar = canvasObject.AddComponent<HealthBarUI>();
            Set(bar, "health", health);
            Set(bar, "fill", fill);
            Set(bar, "delayedFill", delayed);
            Set(bar, "billboard", true);
            Set(bar, "hideOnDeath", true);
        }

        // ---------- Scene ----------

        private static void BuildScene(GameObject playerPrefab, GameObject enemyPrefab)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.55f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.27f, 0.3f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.62f, 0.75f, 0.88f);
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 90f;

            var lightObject = new GameObject("Directional Light");
            Light sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.color = new Color(1f, 0.97f, 0.92f);
            sun.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            BuildVolume();
            BuildEnvironment();

            var playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerInstance.transform.position = new Vector3(0f, 0f, -11f);

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.75f, 0.88f);
            camera.fieldOfView = 55f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 3.3f, -16.2f), Quaternion.Euler(18f, 0f, 0f));
            ThirdPersonCamera thirdPersonCamera = cameraObject.AddComponent<ThirdPersonCamera>();
            Set(thirdPersonCamera, "target", playerInstance.transform);
            Set(thirdPersonCamera, "input", playerInstance.GetComponent<PlayerInputHandler>());

            var managerObject = new GameObject("GameManager");
            HitStop hitStop = managerObject.AddComponent<HitStop>();

            SetOnInstance(playerInstance.GetComponent<PlayerController>(), "cameraTransform", cameraObject.transform);
            SetOnInstance(playerInstance.GetComponent<PlayerCombatFeedback>(), "cameraRig", thirdPersonCamera);
            SetOnInstance(playerInstance.GetComponent<PlayerCombatFeedback>(), "hitStop", hitStop);

            BuildEnemies(enemyPrefab);
            GameHUD hud = BuildHud(playerInstance.GetComponent<Health>());

            GameManager manager = managerObject.AddComponent<GameManager>();
            Set(manager, "playerHealth", playerInstance.GetComponent<Health>());
            Set(manager, "playerInput", playerInstance.GetComponent<PlayerInputHandler>());
            Set(manager, "hud", hud);

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);

            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(scene => scene.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void BuildVolume()
        {
            AssetDatabase.DeleteAsset(VolumeProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(1.1f);
            bloom.threshold.Override(1f);
            bloom.scatter.Override(0.65f);

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);

            foreach (VolumeComponent component in profile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            AssetDatabase.SaveAssets();

            var volumeObject = new GameObject("Global Volume");
            Volume volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static void BuildEnvironment()
        {
            var environment = new GameObject("Environment");
            environment.AddComponent<ArenaNavMeshBaker>();
            Transform root = environment.transform;

            CreatePrimitive(PrimitiveType.Cube, "Ground", root, new Vector3(0f, -0.5f, 0f), new Vector3(32f, 1f, 32f), materials["M_Ground"], true);

            const float half = 16.5f;
            Material wall = materials["M_Wall"];
            CreatePrimitive(PrimitiveType.Cube, "Wall_North", root, new Vector3(0f, WallHeight * 0.5f, half), new Vector3(34f, WallHeight, 1f), wall, true);
            CreatePrimitive(PrimitiveType.Cube, "Wall_South", root, new Vector3(0f, WallHeight * 0.5f, -half), new Vector3(34f, WallHeight, 1f), wall, true);
            CreatePrimitive(PrimitiveType.Cube, "Wall_East", root, new Vector3(half, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, 32f), wall, true);
            CreatePrimitive(PrimitiveType.Cube, "Wall_West", root, new Vector3(-half, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, 32f), wall, true);

            CreatePrimitive(PrimitiveType.Cube, "Gate_Left", root, new Vector3(-8f, 2.2f, 13f), new Vector3(1.4f, 4.4f, 1.4f), wall, true);
            CreatePrimitive(PrimitiveType.Cube, "Gate_Right", root, new Vector3(-1f, 2.2f, 13f), new Vector3(1.4f, 4.4f, 1.4f), wall, true);
            CreatePrimitive(PrimitiveType.Cube, "Gate_Top", root, new Vector3(-4.5f, 4.8f, 13f), new Vector3(8.4f, 0.9f, 1.4f), wall, true);

            Material obstacle = materials["M_Obstacle"];
            Vector3[] capsules = { new Vector3(-6f, 1.6f, 3f), new Vector3(-3.6f, 1.6f, 5.4f), new Vector3(6f, 1.6f, -5f) };
            for (int i = 0; i < capsules.Length; i++)
            {
                CreatePrimitive(PrimitiveType.Capsule, $"Capsule_{i + 1:00}", root, capsules[i], new Vector3(2.2f, 1.6f, 2.2f), obstacle, true);
            }

            Vector3[] cylinders = { new Vector3(4f, 0.7f, 4f), new Vector3(8f, 0.7f, 1f), new Vector3(-8f, 0.7f, -6f) };
            for (int i = 0; i < cylinders.Length; i++)
            {
                CreatePrimitive(PrimitiveType.Cylinder, $"Cylinder_{i + 1:00}", root, cylinders[i], new Vector3(1.8f, 0.7f, 1.8f), obstacle, true);
            }

            Vector3[] crates = { new Vector3(10f, 0.75f, 11f), new Vector3(12.5f, 0.75f, 8f), new Vector3(-12f, 0.75f, 9f), new Vector3(11f, 0.75f, -11f) };
            for (int i = 0; i < crates.Length; i++)
            {
                CreatePrimitive(PrimitiveType.Cube, $"Crate_{i + 1:00}", root, crates[i], new Vector3(1.5f, 1.5f, 1.5f), materials["M_Crate"], true);
            }
        }

        private static void BuildEnemies(GameObject enemyPrefab)
        {
            var spawns = new[]
            {
                new { Position = new Vector3(-10f, 0f, 5f), Route = new[] { new Vector3(-13f, 0f, 2f), new Vector3(-13f, 0f, 12f), new Vector3(-9f, 0f, 9f) } },
                new { Position = new Vector3(8f, 0f, 7f), Route = new[] { new Vector3(13f, 0f, 4f), new Vector3(7f, 0f, 12f), new Vector3(4f, 0f, 8f) } },
                new { Position = new Vector3(0f, 0f, 1f), Route = new[] { new Vector3(-2f, 0f, -2f), new Vector3(2.5f, 0f, -1f), new Vector3(0f, 0f, 8f) } },
                new { Position = new Vector3(11f, 0f, -4f), Route = new[] { new Vector3(13f, 0f, -13f), new Vector3(13f, 0f, -2f) } }
            };

            Transform routesRoot = new GameObject("PatrolRoutes").transform;
            Transform enemiesRoot = new GameObject("Enemies").transform;

            for (int i = 0; i < spawns.Length; i++)
            {
                Transform route = CreateEmpty($"Route_{i + 1:00}", routesRoot, Vector3.zero);
                var points = new Transform[spawns[i].Route.Length];
                for (int p = 0; p < points.Length; p++)
                {
                    points[p] = CreateEmpty($"Point_{p + 1}", route, spawns[i].Route[p]);
                }

                var enemy = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab, enemiesRoot);
                enemy.name = $"Enemy_{i + 1:00}";
                enemy.transform.position = spawns[i].Position;
                enemy.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

                EnemyController controller = enemy.GetComponent<EnemyController>();
                var serialized = new SerializedObject(controller);
                SerializedProperty array = serialized.FindProperty("patrolPoints");
                array.arraySize = points.Length;
                for (int p = 0; p < points.Length; p++)
                {
                    array.GetArrayElementAtIndex(p).objectReferenceValue = points[p];
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            }
        }

        private static GameHUD BuildHud(Health playerHealth)
        {
            var canvasObject = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var canvasRect = (RectTransform)canvasObject.transform;

            RectTransform barRoot = CreateImage("PlayerHealthBar", canvasRect, new Color(0f, 0f, 0f, 0.7f));
            barRoot.anchorMin = barRoot.anchorMax = new Vector2(0f, 1f);
            barRoot.pivot = new Vector2(0f, 1f);
            barRoot.sizeDelta = new Vector2(420f, 30f);
            barRoot.anchoredPosition = new Vector2(40f, -40f);
            RectTransform delayed = CreateImage("DelayedFill", barRoot, new Color(1f, 0.85f, 0.3f));
            RectTransform fill = CreateImage("Fill", barRoot, new Color(0.25f, 0.85f, 0.35f));
            Text hpLabel = CreateText("Label", barRoot, "HP", 22, TextAnchor.MiddleLeft, Color.white);
            ((RectTransform)hpLabel.transform).offsetMin = new Vector2(10f, 0f);

            HealthBarUI bar = barRoot.gameObject.AddComponent<HealthBarUI>();
            Set(bar, "health", playerHealth);
            Set(bar, "fill", fill);
            Set(bar, "delayedFill", delayed);

            Text enemiesText = CreateText("EnemiesText", canvasRect, "Enemies: 4 / 4", 30, TextAnchor.UpperRight, Color.white);
            var enemiesRect = (RectTransform)enemiesText.transform;
            enemiesRect.anchorMin = enemiesRect.anchorMax = new Vector2(1f, 1f);
            enemiesRect.pivot = new Vector2(1f, 1f);
            enemiesRect.sizeDelta = new Vector2(400f, 50f);
            enemiesRect.anchoredPosition = new Vector2(-40f, -36f);

            Text controls = CreateText("ControlsHint", canvasRect,
                "WASD - move   Shift - sprint   Space - jump   LMB - attack (combo)   RMB / Ctrl - dodge   Esc - free cursor",
                20, TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.75f));
            var controlsRect = (RectTransform)controls.transform;
            controlsRect.anchorMin = controlsRect.anchorMax = new Vector2(0f, 0f);
            controlsRect.pivot = new Vector2(0f, 0f);
            controlsRect.sizeDelta = new Vector2(1400f, 40f);
            controlsRect.anchoredPosition = new Vector2(40f, 30f);

            RectTransform messagePanel = CreateImage("MessagePanel", canvasRect, new Color(0f, 0f, 0f, 0.6f));
            Text messageText = CreateText("MessageText", messagePanel, "YOU DIED", 64, TextAnchor.MiddleCenter, Color.white);
            messageText.fontStyle = FontStyle.Bold;

            GameHUD hud = canvasObject.AddComponent<GameHUD>();
            Set(hud, "enemiesText", enemiesText);
            Set(hud, "messageText", messageText);
            Set(hud, "messagePanel", messagePanel.gameObject);
            return hud;
        }

        // ---------- Helpers ----------

        private static Transform FindDeep(Transform parent, string nameEnd)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.EndsWith(nameEnd))
                {
                    return child;
                }
            }

            return null;
        }

        private static Vector3 InverseLossyScale(Transform target)
        {
            Vector3 scale = target.lossyScale;
            return new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
        }

        private static Transform CreateEmpty(string name, Transform parent, Vector3 localPosition)
        {
            var gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            return gameObject.transform;
        }

        private static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material, bool keepCollider = false)
        {
            GameObject primitive = GameObject.CreatePrimitive(type);
            primitive.name = name;
            primitive.transform.SetParent(parent, false);
            primitive.transform.localPosition = localPosition;
            primitive.transform.localScale = localScale;
            primitive.GetComponent<MeshRenderer>().sharedMaterial = material;

            if (!keepCollider)
            {
                Object.DestroyImmediate(primitive.GetComponent<Collider>());
            }

            return primitive;
        }

        private static RectTransform CreateImage(string name, RectTransform parent, Color color)
        {
            var imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)imageObject.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static Text CreateText(string name, RectTransform parent, string content, int size, TextAnchor alignment, Color color)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)textObject.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Text text = textObject.GetComponent<Text>();
            text.font = uiFont;
            text.text = content;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void SetOnInstance(Object target, string property, Object value)
        {
            Set(target, property, value);
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        private static void Set(Object target, string property, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty prop = serialized.FindProperty(property);
            if (prop == null)
            {
                Debug.LogError($"[CombatPrototype] Property '{property}' not found on {target.GetType().Name}");
                return;
            }

            switch (value)
            {
                case Object reference:
                    prop.objectReferenceValue = reference;
                    break;
                case float number:
                    prop.floatValue = number;
                    break;
                case bool flag:
                    prop.boolValue = flag;
                    break;
                case int integer when prop.propertyType == SerializedPropertyType.Enum:
                    prop.enumValueIndex = integer;
                    break;
                case int integer:
                    prop.intValue = integer;
                    break;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
