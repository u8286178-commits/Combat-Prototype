using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CombatPrototype.Combat;
using CombatPrototype.Core;
using CombatPrototype.Enemies;
using CombatPrototype.HealthSystem;
using CombatPrototype.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CombatPrototype.EditorTools
{
    /// <summary>
    /// Wires the Mixamo characters and animations from Assets/_Project/Art/Characters into the
    /// Player and Enemy prefabs: Humanoid avatars, animation clips, one AnimatorController with
    /// Speed-driven locomotion, and a humanoid model with an Animator in place of the capsule
    /// placeholder. The procedural Arena rebuild in <see cref="CombatPrototypeBuilder"/> does not
    /// touch Art/Characters, so these prefab edits survive it.
    /// </summary>
    public static class CharacterRigBuilder
    {
        private const string Root = "Assets/_Project";
        private const string CharactersDir = Root + "/Art/Characters";
        private const string BaseCharacterFbx = CharactersDir + "/X Bot.fbx";
        private const string ControllerPath = CharactersDir + "/CombatCharacter.controller";

        /// <summary>Animation state name (Animator + CharacterAnimator) to the Mixamo file it comes from.</summary>
        private static readonly (string State, string File, bool Loop)[] Clips =
        {
            ("Idle", "Sword And Shield Idle", true),
            ("Walk", "Sword And Shield Walk", true),
            ("Run", "Sword And Shield Run", true),
            ("Attack1", "Sword And Shield Slash", false),
            ("Attack2", "Sword And Shield Slash (1)", false),
            ("Attack3", "Sword And Shield Slash (2)", false),
            ("Dodge", "Sprinting Forward Roll", false),
            ("Jump", "Sword And Shield Jump", false),
            ("Hit", "Sword And Shield Impact", false),
            ("Death", "Sword And Shield Death", false),
        };

        private static readonly string[] LocomotionClips = { "Idle", "Walk", "Run" };
        private static readonly string[] ActionClips = { "Attack1", "Attack2", "Attack3", "Dodge", "Jump", "Hit" };

        private const string PlayerPrefabPath = Root + "/Prefabs/Player/Player.prefab";
        private const string EnemyPrefabPath = Root + "/Prefabs/Enemies/Enemy.prefab";

        [MenuItem("Tools/Combat Prototype/Apply Character Rig (Mixamo)")]
        public static void Apply()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BaseCharacterFbx) == null)
            {
                Debug.LogError($"[CharacterRig] Missing base character: {BaseCharacterFbx}");
                return;
            }

            try
            {
                AssetDatabase.StartAssetEditing();
                ImportCharacter();
                foreach (var (state, file, loop) in Clips)
                {
                    ImportClip(state, file, loop);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh();
            }

            Avatar avatar = FindAvatar(BaseCharacterFbx);
            if (avatar == null || !avatar.isHuman)
            {
                Debug.LogError($"[CharacterRig] {BaseCharacterFbx} did not produce a valid Humanoid avatar.");
                return;
            }

            var clipAssets = new Dictionary<string, AnimationClip>();
            foreach (var (state, file, _) in Clips)
            {
                AnimationClip clip = FindClip($"{CharactersDir}/{file}.fbx", state);
                if (clip == null)
                {
                    Debug.LogWarning($"[CharacterRig] No clip found for state '{state}' ({file}.fbx)");
                    continue;
                }

                clipAssets[state] = clip;
            }

            AnimatorController controller = BuildController(clipAssets);
            RigPrefab(PlayerPrefabPath, controller, true);
            RigPrefab(EnemyPrefabPath, controller, false);

            AssetDatabase.SaveAssets();
            Debug.Log($"[CharacterRig] Character rig applied. Controller: {ControllerPath}, clips: {clipAssets.Count}/{Clips.Length}");
        }

        // ---------- Import ----------

        private static void ImportCharacter()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(BaseCharacterFbx);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.SaveAndReimport();
        }

        private static void ImportClip(string state, string file, bool loop)
        {
            string path = $"{CharactersDir}/{file}.fbx";
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
            {
                Debug.LogWarning($"[CharacterRig] Missing animation file: {path}");
                return;
            }

            Avatar avatar = FindAvatar(BaseCharacterFbx);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;
            importer.importAnimation = true;

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    clips[i].name = clips.Length == 1 ? state : $"{state}_{i}";
                    clips[i].loopTime = loop;
                    clips[i].loopPose = loop;
                    clips[i].lockRootRotation = true;
                    clips[i].keepOriginalOrientation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].keepOriginalPositionY = true;
                    clips[i].lockRootPositionXZ = false;
                    clips[i].keepOriginalPositionXZ = false;
                }

                importer.clipAnimations = clips;
            }

            importer.SaveAndReimport();
        }

        private static Avatar FindAvatar(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        }

        private static AnimationClip FindClip(string path, string preferredName)
        {
            List<AnimationClip> all = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToList();
            if (all.Count == 0)
            {
                return null;
            }

            return all.FirstOrDefault(c => c.name == preferredName)
                ?? all.FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                ?? all[0];
        }

        // ---------- Controller ----------

        private static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
        {
            // Rebuild the existing controller in place: deleting and recreating the asset leaves
            // prefabs pointing at a destroyed object until the editor reloads them.
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }
            else
            {
                foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(ControllerPath))
                {
                    if (sub != null && sub != controller)
                    {
                        UnityEngine.Object.DestroyImmediate(sub, true);
                    }
                }

                controller.parameters = Array.Empty<AnimatorControllerParameter>();
                controller.layers = Array.Empty<AnimatorControllerLayer>();
                controller.AddLayer("Base Layer");
            }

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("ActionSpeed", AnimatorControllerParameterType.Float);

            AnimatorControllerParameter[] parameters = controller.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name == "ActionSpeed")
                {
                    parameters[i].defaultFloat = 1f;
                }
            }

            controller.parameters = parameters;

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState locomotion = controller.CreateBlendTreeInController(CharacterAnimator.Locomotion, out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips["Idle"], 0f);
            tree.AddChild(clips["Walk"], 0.55f);
            tree.AddChild(clips["Run"], 1f);
            stateMachine.defaultState = locomotion;

            foreach (string action in ActionClips)
            {
                if (!clips.TryGetValue(action, out AnimationClip clip))
                {
                    continue;
                }

                AnimatorState state = stateMachine.AddState(action);
                state.motion = clip;
                state.speedParameter = "ActionSpeed";
                state.speedParameterActive = true;

                AnimatorStateTransition back = state.AddTransition(locomotion);
                back.hasExitTime = true;
                back.exitTime = 0.85f;
                back.duration = 0.15f;
                back.hasFixedDuration = true;
            }

            if (clips.TryGetValue(CharacterAnimator.Death, out AnimationClip death))
            {
                stateMachine.AddState(CharacterAnimator.Death).motion = death;
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ---------- Prefabs ----------

        private static void RigPrefab(string prefabPath, AnimatorController controller, bool isPlayer)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogWarning($"[CharacterRig] Prefab not found: {prefabPath}");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform model = root.transform.Find("Model");
                if (model == null)
                {
                    Debug.LogWarning($"[CharacterRig] {prefabPath} has no 'Model' child; skipped.");
                    return;
                }

                if (model.GetComponent<Animator>() != null)
                {
                    // The controller asset is recreated on every run, so rebind it.
                    Animator existing = model.GetComponent<Animator>();
                    existing.runtimeAnimatorController = controller;
                    existing.avatar = FindAvatar(BaseCharacterFbx);
                    EnsureWeapon(root, existing, null, isPlayer);
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    Debug.Log($"[CharacterRig] {prefabPath} already has an animated Model; controller and weapon refreshed.");
                    return;
                }

                // Remember what the placeholder model was used for before replacing it.
                Transform weaponPivot = model.Find("WeaponPivot");
                Transform salvagedSword = weaponPivot != null ? FindDeep(weaponPivot, "Sword") : null;
                if (salvagedSword != null)
                {
                    // Detach the sword so it survives the placeholder model being destroyed.
                    salvagedSword.SetParent(root.transform, false);
                }

                Material body = isPlayer
                    ? AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_PlayerBody.mat")
                    : AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_EnemyBody.mat");
                if (body == null)
                {
                    body = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_Enemy.mat");
                }

                UnityEngine.Object.DestroyImmediate(model.gameObject);

                GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(BaseCharacterFbx);
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
                instance.name = "Model";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                // The Mixamo fbx imports with its own Animator; reuse it and bind the controller.
                Animator animator = instance.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = instance.AddComponent<Animator>();
                }

                animator.runtimeAnimatorController = controller;
                animator.avatar = FindAvatar(BaseCharacterFbx);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                if (body != null)
                {
                    foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                    {
                        Material[] shared = renderer.sharedMaterials;
                        for (int i = 0; i < shared.Length; i++)
                        {
                            shared[i] = body;
                        }

                        renderer.sharedMaterials = shared;

                        if (renderer is SkinnedMeshRenderer skinned)
                        {
                            skinned.updateWhenOffscreen = true;
                        }
                    }
                }

                EnsureWeapon(root, animator, salvagedSword, isPlayer);

                // The capsule placeholder used a procedural swing; the humanoid plays real clips.
                WeaponSwingVisual swing = root.GetComponent<WeaponSwingVisual>();
                if (swing != null)
                {
                    UnityEngine.Object.DestroyImmediate(swing);
                }

                // Keep the hit volume at chest height of the humanoid.
                Transform attackOrigin = root.transform.Find("AttackOrigin");
                if (attackOrigin != null)
                {
                    attackOrigin.localPosition = new Vector3(0f, 1.1f, 0f);
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name || child.name.EndsWith(":" + name))
                {
                    return child;
                }
            }

            return null;
        }

        // ---------- Weapon ----------

        private static readonly Vector3 SwordGripOffset = new Vector3(0f, 0.08f, 0.03f);
        private static readonly Vector3 SwordGripEuler = new Vector3(90f, 0f, 0f);

        /// <summary>
        /// Makes sure the character holds a sword in its right hand and that WeaponTrail drives its trail.
        /// Reuses <paramref name="salvagedSword"/> (from the capsule placeholder) when given, otherwise builds one.
        /// </summary>
        private static void EnsureWeapon(GameObject root, Animator animator, Transform salvagedSword, bool isPlayer)
        {
            Transform hand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (hand == null)
            {
                hand = FindDeep(animator.transform, "RightHand");
            }

            Transform parent = hand != null ? hand : animator.transform;
            Transform socket = parent.Find("WeaponSocket");
            if (socket == null)
            {
                socket = new GameObject("WeaponSocket").transform;
                socket.SetParent(parent, false);
            }

            Vector3 handScale = parent.lossyScale;
            socket.localPosition = Vector3.zero;
            socket.localRotation = Quaternion.identity;
            socket.localScale = new Vector3(
                handScale.x != 0f ? 1f / handScale.x : 1f,
                handScale.y != 0f ? 1f / handScale.y : 1f,
                handScale.z != 0f ? 1f / handScale.z : 1f);

            Transform align = socket.Find("SwordAlign");
            if (align == null)
            {
                align = new GameObject("SwordAlign").transform;
                align.SetParent(socket, false);
            }

            align.localPosition = SwordGripOffset;
            align.localRotation = Quaternion.Euler(SwordGripEuler);
            align.localScale = Vector3.one;

            Transform sword = align.Find("Sword");
            if (sword == null && salvagedSword != null)
            {
                sword = salvagedSword;
                sword.SetParent(align, false);
            }

            if (sword == null)
            {
                sword = BuildSword(align, isPlayer);
            }

            sword.localPosition = Vector3.zero;
            sword.localRotation = Quaternion.identity;
            sword.localScale = Vector3.one;

            WeaponTrail weaponTrail = root.GetComponent<WeaponTrail>();
            TrailRenderer trail = sword.GetComponentInChildren<TrailRenderer>(true);
            if (weaponTrail != null && trail != null)
            {
                var serialized = new SerializedObject(weaponTrail);
                serialized.FindProperty("trail").objectReferenceValue = trail;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Transform BuildSword(Transform parent, bool isPlayer)
        {
            Material grip = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_Grip.mat");
            Material blade = AssetDatabase.LoadAssetAtPath<Material>(Root + (isPlayer ? "/Materials/M_Blade.mat" : "/Materials/M_EnemyBlade.mat"));
            Material trailMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + (isPlayer ? "/Materials/M_TrailPlayer.mat" : "/Materials/M_TrailEnemy.mat"));

            Transform sword = new GameObject("Sword").transform;
            sword.SetParent(parent, false);
            CreateSwordPart("Grip", sword, Vector3.zero, new Vector3(0.035f, 0.18f, 0.035f), grip);
            CreateSwordPart("Guard", sword, new Vector3(0f, 0.1f, 0f), new Vector3(0.22f, 0.03f, 0.05f), grip);
            CreateSwordPart("Blade", sword, new Vector3(0f, 0.6f, 0f), new Vector3(0.07f, 0.95f, 0.015f), blade);

            Transform trailPoint = new GameObject("Trail").transform;
            trailPoint.SetParent(sword, false);
            trailPoint.localPosition = new Vector3(0f, 0.7f, 0f);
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
            trail.sharedMaterial = trailMaterial;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;
            return sword;
        }

        private static void CreateSwordPart(string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            if (material != null)
            {
                part.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
        }
    }
}
