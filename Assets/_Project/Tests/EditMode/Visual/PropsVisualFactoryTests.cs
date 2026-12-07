using Game.Combat;
using Game.Editor.Visual;
using Game.Hook;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public class PropsVisualFactoryTests
    {
        const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";

        [Test]
        public void PlayerPrefabVisualSetupBindsHookChainSwordAndSlashSprites()
        {
            string[] paths =
            {
                "Assets/_Project/Art/Props/Hook/hook_head.png",
                "Assets/_Project/Art/Props/Hook/chain_link.png",
                "Assets/_Project/Art/Props/Hook/impact_dust.png",
                "Assets/_Project/Art/Props/Sword/nero_sword.png",
                "Assets/_Project/Art/Props/Sword/slash_arc.png"
            };
            foreach (string path in paths)
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

            PropsVisualFactory.Build();
            GameObject player = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var hook = player.GetComponent<GrappleHook>();
                Transform hookVisual = (Transform)ReadField(hook, "hookVisual");
                Assert.AreEqual("hook_head", hookVisual.GetComponentInChildren<SpriteRenderer>().sprite.name);
                Assert.AreEqual("chain_link", ((Sprite)ReadField(
                    player.GetComponent<Game.Feedback.GrappleChainVisual>(), "linkSprite")).name);

                var dust = player.GetComponentInChildren<HookImpactDustVisual>();
                var dustFrames = (Sprite[])ReadField(dust, "frames");
                Assert.AreEqual(3, dustFrames.Length);
                Assert.AreEqual("impact_01", dustFrames[0].name);

                var visual = player.GetComponentInChildren<SwordVisual>();
                var blade = (SpriteRenderer)ReadField(visual, "bladeSpriteRenderer");
                Assert.AreEqual("nero_sword", blade.sprite.name);
                SwordTuning tuning = AssetDatabase.LoadAssetAtPath<SwordTuning>("Assets/_Project/Data/Tuning/SwordTuning.asset");
                Assert.That(blade.transform.localScale.x, Is.EqualTo(tuning.bladeVisualScale).Within(0.001f));
                Assert.That(tuning.bladeSprite, Is.SameAs(blade.sprite));
                Assert.That(tuning.BladeHitboxLength(tuning.bladeRadius), Is.GreaterThan(tuning.bladeRadius));
                Assert.AreEqual(3, visualStepFrames(visual, 0).Length);
                Assert.AreEqual(3, visualStepFrames(visual, 1).Length);
                Assert.AreEqual(3, visualStepFrames(visual, 2).Length);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }

        static Sprite[] visualStepFrames(SwordVisual visual, int index)
        {
            System.Array steps = (System.Array)ReadField(visual, "spriteSteps");
            object step = steps.GetValue(index);
            var frames = (Sprite[])step.GetType().GetField("frames",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                .GetValue(step);
            return frames;
        }

        static object ReadField(object target, string name)
        {
            return target.GetType().GetField(name,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(target);
        }
    }
}
