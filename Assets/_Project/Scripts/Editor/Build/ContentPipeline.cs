using Game.Editor.Enemies;
using Game.Editor.Boss;
using Game.Editor.Audio;
using Game.Editor.Level;
using Game.Editor.Import;
using Game.Editor.Sandbox;
using Game.Editor.UI;
using Game.Hook;
using Game.Player;
using Game.Visual;
using Game.VFX;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Build
{
    /// <summary>
    /// Koddan üretilen bütün içeriği sırayla kurar: oyuncu canı, arayüz ve sahne akışı, düşmanlar, boss, Level_01.
    /// Sıra önemlidir: bölüm kurucu prefab'ları, prefab'lar olay asset'lerini kullanır. Var olan ayar değerleri ezilmez.
    /// Batchmode: Unity.exe -batchmode -quit -projectPath . -executeMethod Game.Editor.Build.ContentPipeline.BuildAllContent
    /// </summary>
    public static class ContentPipeline
    {
        [MenuItem("Tools/Kanca/Tum Icerigi Kur")]
        public static void BuildAllContent()
        {
            Step("Roslyn yalnız Editor", EditorOnlyPluginPolicy.ApplyAll);
            Step("Türkçe piksel font atlası", Game.Editor.UI.FontAtlasFactory.Build);
            Step("Kanca çekişi görsel ayarları", ConfigurePullVisualTuning);
            Step("Ekip karakter sprite sheetleri", PrefabFactory.PrepareTeamVisualSheets);
            Step("Brute görsel sheetleri", Game.Editor.Brute.BruteArtFactory.Build);
            Step("Walker visuals", Game.Editor.Art.Walker.WalkerVisualFactory.Build);
            Step("Animasyon setleri", SpriteAnimSetBuilder.BuildFromMenu);
            Step("John v2 saldırı klipleri ve soketleri", JohnV2VisualSetFactory.Build);
            Step("Aseprite saldırı hitbox JSON", Game.Editor.Combat.AttackDefinitionFactory.ImportHitboxesIfAvailable);
            Step("Oyun hissi VFX ayarı", Game.Editor.VFX.FeelVfxFactory.CreateTuning);
            Step("Oyuncu ve savaş prefabları", PrefabFactory.BuildMenu);
            Step("Hareket profilleri", Game.Editor.Player.MovementProfilesFactory.Build);
            Step("Oyuncu aurası", Game.Editor.VFX.PlayerAuraFactory.Build);
            Step("Kanca ve kılıç görselleri", Game.Editor.Visual.PropsVisualFactory.Build);
            Step("Oyuncu canı", PlayerHealthSetup.Apply);
            Step("John sprite soketleri", BindPlayerSockets);
            Step("Arayüz ve sahne akışı", UiFactory.BuildAll);
            Step("Nero diyalog arayüzü", UiArtFactory.BuildAll);
            Step("Anlatı verisi", Game.Editor.Story.StoryDataFactory.BuildStoryData);
            Step("Düşmanlar", EnemyFactory.BuildAll);
            Step("Düşman AI cilası", EnemyAiPolishFactory.BuildAll);
            Step("Düşman vuruş hissi", EnemyVisualFeedbackFactory.BuildAll);
            Step("VFX prefab bağlama", Game.Editor.VFX.FeelVfxPrefabBinder.Apply);
            Step("Bölüm öğeleri", LevelPropFactory.BuildMenu);
            Step("Meşale", TorchPrefabFactory.BuildFromAvailableTheme);
            Step("Tema karoları", ThemeTileFactory.BuildFromAvailableThemes);
            Step("Level_01", LevelBuilder.BuildLevel01);
            Step("Kule platform görselleri", LevelPropFactory.ApplyLevelVisuals);
            Step("Kilise dekoru", Game.Editor.Level.Decor.ChurchDecorFactory.BuildActiveLevel01);
            Step("Kilise ortam VFX", Game.Editor.VFX.AmbientVfxFactory.BuildLevel01);
            Step("Dev Sandbox", DevSandboxSetup.Build);
            Step("Boss", BossFactory.BuildAll);
            Step("Kalkanlı Ağır", HeavyBossFactory.BuildAll);
            Step("Boss sunumu", Game.Editor.Boss.BossPresentationFactory.BuildAll);
            Step("Ses kutuphanesi ve import ayarlari", SfxLibraryFactory.Build);
            Step("Müzik ve ambiyans", MusicFactory.BuildMusicRuntime);
            Step("QA Sandbox", Game.Editor.QA.SandboxQaFactory.Build);
            Step("Işıklandırma", Game.Editor.Lighting.LightingFactory.BuildAll);
            Step("Post FX profili", Game.Editor.Rendering.PostFxFactory.Build);
            Step("John v2 görsel setlerini oyuncu prefablarına geri bağla", JohnV2VisualSetFactory.AssignExisting);
            Step("Piksel font rollerini ve 480x270 UI ölçeğini uygula", Game.Editor.UI.FontSceneMigration.Apply);
            AssetDatabase.SaveAssets();
            Debug.Log("[ContentPipeline] Tüm içerik kuruldu.");
        }

        public static void BindPlayerSockets()
        {
            SpriteSocketSet set = Game.Editor.Visual.SpriteSocketSetImporter.ImportJsonToAsset();
            BindPlayerSockets("Assets/_Project/Prefabs/Player.prefab", set);
            BindPlayerSockets("Assets/_Project/Prefabs/PlayerRig.prefab", set);
        }

        static void BindPlayerSockets(string path, SpriteSocketSet set)
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                PlayerArmRig rig = prefab.GetComponentInChildren<PlayerArmRig>(true);
                PlayerAnimDriver driver = rig != null ? rig.GetComponentInChildren<PlayerAnimDriver>(true) : null;
                if (rig == null || driver == null)
                    throw new System.InvalidOperationException(path + " içinde PlayerArmRig/PlayerAnimDriver bulunamadı.");

                Transform shoulder = rig.transform.Find("AimShoulderSocket");
                bool changed = false;
                if (shoulder == null)
                {
                    shoulder = new GameObject("AimShoulderSocket").transform;
                    shoulder.SetParent(rig.transform, false);
                    changed = true;
                }

                changed |= SetReference(rig, "socketSet", set);
                changed |= SetReference(rig, "shoulderAimSocket", shoulder);
                changed |= SetReference(driver, "socketSet", set);
                if (changed) PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        static bool SetReference(UnityEngine.Object target, string name, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null)
                throw new System.InvalidOperationException(target.name + " alanı bulunamadı: " + name);
            if (property.objectReferenceValue == value) return false;
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        static void ConfigurePullVisualTuning()
        {
            var rig = AssetDatabase.LoadAssetAtPath<PlayerRigTuning>("Assets/_Project/Data/Tuning/PlayerRigTuning.asset");
            if (rig != null)
            {
                rig.pullSpriteLeanDegrees = 40f;
                rig.maxPullLeanDegrees = 12f;
                EditorUtility.SetDirty(rig);
            }
            var hook = AssetDatabase.LoadAssetAtPath<GrappleHookTuning>("Assets/_Project/Data/Tuning/GrappleHookTuning.asset");
            if (hook != null)
            {
                hook.chainPullTightness = 0.18f;
                hook.chainLaunchPulse = 0.14f;
                hook.chainResponseDuration = 0.2f;
                EditorUtility.SetDirty(hook);
            }
            var feel = AssetDatabase.LoadAssetAtPath<FeelVfxTuning>("Assets/_Project/Data/Tuning/FeelVfxTuning.asset");
            if (feel != null)
            {
                feel.hookDustCount = 0f;
                EditorUtility.SetDirty(feel);
            }
        }

        static void Step(string label, System.Action action)
        {
            Debug.Log("[ContentPipeline] " + label + "...");
            action();
            AssetDatabase.SaveAssets();
        }
    }
}
