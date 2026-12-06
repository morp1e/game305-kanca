using Game.Combat;
using Game.Core;
using Game.Editor.Import;
using Game.Editor.Sandbox;
using Game.Enemies;
using Game.Hook;
using Game.Visual;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
namespace Game.Editor.Enemies
{
    /// <summary>Düşman ayarlarını ve prefablarını idempotent biçimde üretir.</summary>
    public static class EnemyFactory
    {
        const string DataPath = "Assets/_Project/Data/Enemies";
        const string PrefabPath = "Assets/_Project/Prefabs/Enemies";
        const string SpritePath = "Assets/_Project/Art/Pixel/_Greybox/greybox_square.png";
        const string EventPath = "Assets/_Project/Data/Events/Event_PlayerRespawn.asset";
        const string SwordTuningPath = "Assets/_Project/Data/Tuning/SwordTuning.asset";
        const string VisualDataPath = "Assets/_Project/Data/Visual";
        const string ProjectileVisualSetPath = VisualDataPath + "/SpitterProjectile.asset";
        const string ProjectileAnimationPath = VisualDataPath + "/SpitterProjectile.anim";
        const string ProjectileControllerPath = VisualDataPath + "/SpitterProjectile.controller";
        [MenuItem("Tools/Kanca/Dusmanlari Kur")]
        public static void BuildAll()
        {
            PrefabFactory.PrepareTeamVisualSheets();
            SpriteAnimSetBuilder.BuildFromMenu();
            EnsureFolder("Assets/_Project/Data");
            EnsureFolder(DataPath);
            EnsureFolder("Assets/_Project/Prefabs");
            EnsureFolder(PrefabPath);
            EnsureDebugSettings();
            ProjectileDefinition projectileDefinition = GetAsset<ProjectileDefinition>(DataPath + "/ProjectileDef_Spit.asset");
            Projectile projectilePrefab = BuildProjectile(projectileDefinition);
            GameEvent respawn = AssetDatabase.LoadAssetAtPath<GameEvent>(EventPath);
            SwordTuning swordTuning = AssetDatabase.LoadAssetAtPath<SwordTuning>(SwordTuningPath);
            BuildEnemy("Walker", typeof(WalkerBrain), new Color(1f, .48f, .12f), new Vector2(1.1f, 1.8f), 2f, 2f, 5f, 6f, .4f, .8f, 1f, 3f, HookWeightClass.Light, projectileDefinition, projectilePrefab, respawn, swordTuning);
            BuildEnemy("Flyer", typeof(FlyerBrain), new Color(.65f, .32f, .9f), new Vector2(.7f, 1.5f), 2f, 3f, 6f, 7f, .35f, .7f, .8f, 0f, HookWeightClass.Light, projectileDefinition, projectilePrefab, respawn, swordTuning);
            BuildEnemy("Spitter", typeof(SpitterBrain), new Color(.24f, .8f, .28f), new Vector2(.9f, 1.6f), 3f, 0f, 0f, 9f, .5f, .2f, 1.8f, 3f, HookWeightClass.Light, projectileDefinition, projectilePrefab, respawn, swordTuning);
            BuildEnemy("Brute", typeof(BruteBrain), new Color(.48f, .12f, .15f), new Vector2(1.3f, 2.4f), 5f, 1.5f, 1.5f, 6f, .6f, .2f, 1.5f, 3f, HookWeightClass.Heavy, projectileDefinition, projectilePrefab, respawn, swordTuning);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Düşman tanımları ve prefabları kuruldu.");
        }
        static void EnsureDebugSettings()
        {
            const string path = DataPath + "/EnemyDebugSettings.asset";
            if (AssetDatabase.LoadAssetAtPath<EnemyDebugSettings>(path) != null) return;
            EnemyDebugSettings settings = ScriptableObject.CreateInstance<EnemyDebugSettings>();
            AssetDatabase.CreateAsset(settings, path);
            EditorUtility.SetDirty(settings);
        }
        static void BuildEnemy(string name, System.Type brainType, Color color, Vector2 size, float health, float speed, float chase, float radius, float telegraph, float attack, float recover, float gravity, HookWeightClass weight, ProjectileDefinition projectile, Projectile projectilePrefab, GameEvent respawn, SwordTuning swordTuning)
        {
            string definitionPath = DataPath + "/EnemyDef_" + name + ".asset";
            bool newDefinition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(definitionPath) == null;
            EnemyDefinition definition = GetAsset<EnemyDefinition>(definitionPath);
            definition.visualSet = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(VisualDataPath + "/" + name + ".asset");
            if (newDefinition)
            {
                definition.maxHealth = health;
                definition.gravityScale = gravity;
                definition.moveSpeed = speed;
                definition.chaseSpeed = chase;
                definition.detectionRadius = radius;
                definition.loseTargetRadius = radius + 2f;
                definition.searchDuration = 2f;
                definition.searchArrivalTolerance = .1f;
                definition.lookInterval = .5f;
                definition.turnPause = .35f;
                definition.preferredSpacing = 3.5f;
                definition.spacingTolerance = .25f;
                definition.waitMoveSpeed = .75f;
                definition.attackTokenRetryInterval = .25f;
                definition.telegraphDuration = telegraph;
                definition.attackDuration = attack;
                definition.recoverDuration = recover;
                definition.shieldArcDegrees = name == "Brute" ? 120f : 0f;
                definition.knockbackResistance = name == "Brute" ? 1f : 0f;
                definition.attackCooldown = name == "Spitter" ? 1.8f : recover;
                definition.attackBoxSize = new Vector2(2f, 1.5f);
                if (name == "Brute")
                {
                    definition.attackDamage = 2f;
                    definition.attackBoxForward = 1f;
                    definition.attackRange = 2f;
                    definition.noticeWaitDuration = .15f;
                }
            }
            if (name == "Brute")
            {
                definition.turnPause = .35f;
                definition.attackRange = 2f;
                definition.attackBoxForward = 1f;
                definition.noticeWaitDuration = .15f;
            }
            else if (name == "Walker")
            {
                definition.turnPause = .35f;
            }
            definition.minPatrolSegment = 1f;
            definition.patrolEndDwell = .6f;
            definition.minTurnInterval = 1f;
            definition.stationaryPatrolRangeThreshold = .05f;
            definition.flyerCastSkin = .02f;
            definition.flyerReturnBlockedTimeout = .75f;
            definition.patrolProbeStep = .2f;
            definition.patrolArrivalEpsilon = .06f;
                definition.patrolGroundProbeDistance = .5f;
            definition.patrolWallProbeDistance = .2f;
            definition.reprobeInterval = .4f;
            definition.rearDetectionRadius = Mathf.Min(2f, definition.detectionRadius);
            definition.reactionDelay = .08f;
            definition.loseGrace = .5f;
            definition.memoryDuration = 3f;
            definition.leashDistance = 10f;
            definition.reengageCooldown = .75f;
            definition.stuckTime = 1f;
            definition.stuckMinProgress = .1f;
            definition.attackTokenCost = name == "Brute" ? 2 : 1;
            definition.turnAroundDelay = name == "Brute" ? .35f : 0f;
            definition.groundLayers = LayerMask.GetMask("Ground");
            definition.projectile = name == "Spitter" ? projectile : null;
            // Alanlar CreateAsset'ten sonra C# ile yazıldı; işaretlenmezse Unity diske varsayılanları kaydeder
            // (2026-10-30: dört tanımın hepsi Walker değerleriyle kalmıştı).
            EditorUtility.SetDirty(definition);
            string prefab = PrefabPath + "/" + name + ".prefab";
            bool newPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefab) == null;
            GameObject root = LoadOrCreateRoot(name, prefab, out bool loadedContents);
            if (newPrefab) root.layer = LayerMask.NameToLayer("Enemy");
            SpriteRenderer renderer = EnsureVisual(root, size, color, definition.visualSet, newPrefab);
            root.transform.localScale = Vector3.one;
            Rigidbody2D body = Ensure<Rigidbody2D>(root);
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = definition.gravityScale;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            BoxCollider2D collider = Ensure<BoxCollider2D>(root);
            if (newPrefab) collider.isTrigger = false;
            ContactDamage contact = Ensure<ContactDamage>(root);
            if (newPrefab) Set(contact, "damage", definition.contactDamage);
            HookPullable pullable = Ensure<HookPullable>(root);
            if (newPrefab) Set(pullable, "weightClass", (int)weight);
            Set(pullable, "body", body);
            EnemyBrain brain = root.GetComponent(brainType) as EnemyBrain;
            if (brain == null) brain = root.AddComponent(brainType) as EnemyBrain;
            Set(brain, "definition", definition);
            EnemyHealth enemyHealth = Ensure<EnemyHealth>(root);
            Set(enemyHealth, "definition", definition);
            Set(enemyHealth, "brain", brain);
            Set(enemyHealth, "playerRespawnEvent", respawn);
            CombatHitReaction reaction = Ensure<CombatHitReaction>(root);
            if (swordTuning != null) Set(reaction, "tuning", swordTuning);
            collider.size = size;
            Transform visualTransform = root.transform.Find("Visual");
            if (definition.visualSet != null)
                visualTransform.localPosition = new Vector3(collider.offset.x, collider.offset.y - size.y * .5f, 0f);
            else
                visualTransform.localPosition = collider.offset;
            if (name == "Spitter")  {
                var spitter = (SpitterBrain)brain;
                Set(spitter, "projectilePrefab", projectilePrefab);
            }
            if (name == "Brute") EnsureShield(root, size);
            SaveRoot(root, prefab, loadedContents);
        }
        static SpriteRenderer EnsureVisual(GameObject root, Vector2 size, Color color, SpriteAnimSet set, bool newPrefab)
        {
            Transform visualTransform = root.transform.Find("Visual");
            GameObject visual = visualTransform != null ? visualTransform.gameObject : new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.layer = root.layer;
            visual.transform.localScale = set == null ? new Vector3(size.x, size.y, 1f) : Vector3.one;
            SpriteRenderer renderer = Ensure<SpriteRenderer>(visual);
            SpriteRenderer oldRenderer = root.GetComponent<SpriteRenderer>();
            if (oldRenderer != null)
            {
                EditorUtility.CopySerialized(oldRenderer, renderer);
                Object.DestroyImmediate(oldRenderer, true);
            }
            if (newPrefab || renderer.sprite == null) renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (newPrefab) renderer.color = color;
            if (set != null)
            {
                renderer.color = Color.white;
                renderer.drawMode = SpriteDrawMode.Simple;
                renderer.size = Vector2.zero;
            }
            SpriteAnimPlayer player = Ensure<SpriteAnimPlayer>(visual);
            SerializedObject serializedPlayer = new SerializedObject(player);
            SerializedProperty setProperty = serializedPlayer.FindProperty("set");
            if (setProperty != null)
            {
                setProperty.objectReferenceValue = set;
                serializedPlayer.ApplyModifiedPropertiesWithoutUndo();
            }
            Ensure<EnemyAnimator>(root);
            return renderer;
        }
        static Projectile BuildProjectile(ProjectileDefinition definition)
        {
            string path = PrefabPath + "/Projectile_Spit.prefab";
            bool newPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path) == null;
            GameObject root = LoadOrCreateRoot("Projectile_Spit", path, out bool loadedContents);
            if (newPrefab) root.layer = LayerMask.NameToLayer("Enemy");
            SpriteRenderer renderer = Ensure<SpriteRenderer>(root);
            SpriteAnimSet visualSet = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(ProjectileVisualSetPath);
            SpriteAnimClip fly = visualSet != null ? visualSet.Find("fly") : null;
            if (fly != null && fly.frames != null && fly.frames.Length > 0)
            {
                renderer.sprite = fly.frames[0];
                Animator animator = Ensure<Animator>(root);
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = BuildProjectileController(fly);
            }
            else if (newPrefab)
            {
                renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
                renderer.color = new Color(.3f, .85f, .3f);
            }
            Rigidbody2D body = Ensure<Rigidbody2D>(root);
            if (newPrefab)  {
                body.bodyType = RigidbodyType2D.Kinematic;
                body.gravityScale = 0f;
            }
            CircleCollider2D collider = Ensure<CircleCollider2D>(root);
            if (newPrefab)  {
                collider.isTrigger = true;
                collider.radius = definition.radius;
            }
            Ensure<Projectile>(root);
            return SaveRoot(root, path, loadedContents).GetComponent<Projectile>();
        }

        static AnimatorController BuildProjectileController(SpriteAnimClip source)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ProjectileAnimationPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, ProjectileAnimationPath);
            }

            float fps = Mathf.Max(0.01f, source.fps);
            clip.frameRate = fps;
            var keys = new ObjectReferenceKeyframe[source.frames.Length + 1];
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = source.frames[i % source.frames.Length]
                };
            }
            var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            AnimationClipSettings clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
            clipSettings.loopTime = source.loop;
            AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
            EditorUtility.SetDirty(clip);

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ProjectileControllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ProjectileControllerPath);
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState state = null;
            foreach (ChildAnimatorState child in stateMachine.states)
            {
                if (child.state.name != "fly") continue;
                state = child.state;
                break;
            }
            if (state == null) state = stateMachine.AddState("fly");
            state.motion = clip;
            stateMachine.defaultState = state;
            EditorUtility.SetDirty(controller);
            return controller;
        }
        static void EnsureShield(GameObject root, Vector2 bodySize)
        {
            Transform child = root.transform.Find("Shield");
            GameObject shield = child != null ? child.gameObject : new GameObject("Shield");
            shield.transform.SetParent(root.transform, false);
            shield.layer = LayerMask.NameToLayer("Enemy");
            shield.transform.localPosition = new Vector3(bodySize.x * .42f, bodySize.y * .1f, 0f);
            shield.transform.localScale = new Vector3(bodySize.x * .2f, bodySize.y * .42f, 1f);
            SpriteRenderer renderer = shield.GetComponent<SpriteRenderer>();
            if (renderer != null) Object.DestroyImmediate(renderer, true);
        }
        static GameObject LoadOrCreateRoot(string name, string path, out bool loadedContents)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            loadedContents = existing != null;
            if (!loadedContents) return new GameObject(name);
            return PrefabUtility.LoadPrefabContents(path);
        }
        static GameObject SaveRoot(GameObject root, string path, bool loadedContents)
        {
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (loadedContents) PrefabUtility.UnloadPrefabContents(root);
            else Object.DestroyImmediate(root);
            return saved;
        }
        static T Ensure<T>(GameObject root) where T : Component  {
            T component = root.GetComponent<T>();
            return component != null ? component : root.AddComponent<T>();
        }
        static T GetAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
        static void Set(Object target, string name, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(name);
            if (property != null && property.objectReferenceValue == null)  {
                property.objectReferenceValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        static void Set(Object target, string name, int value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(name);
            if (property != null)  {
                property.intValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        static void Set(Object target, string name, float value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(name);
            if (property != null && property.floatValue == 0f)  {
                property.floatValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        static void EnsureFolder(string path)
        {
            string current = "Assets";
            foreach (string part in path.Substring(7).Split('/'))  {
                string next = current + "/" + part;
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, part);
                current = next;
            }
        }
    }
}
