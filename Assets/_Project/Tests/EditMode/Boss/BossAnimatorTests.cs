using System.Reflection;
using System.Linq;
using Game.Boss;
using Game.Visual;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class BossAnimatorTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject visual;
        SpriteAnimSet set;
        Sprite[] frames;
        BossAnimator animator;

        [SetUp]
        public void SetUp()
        {
            visual = new GameObject("Visual");
            var renderer = visual.AddComponent<SpriteRenderer>();
            var player = visual.AddComponent<SpriteAnimPlayer>();
            animator = visual.AddComponent<BossAnimator>();
            typeof(BossAnimator).GetField("player", Private).SetValue(animator, player);

            frames = new Sprite[8];
            string[] names = { "idle", "move", "windup", "attack", "recover", "hurt", "stagger", "death" };
            var clips = new SpriteAnimClip[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                frames[i] = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
                clips[i] = new SpriteAnimClip { name = names[i], frames = new[] { frames[i] }, loop = i != 5 };
            }
            set = ScriptableObject.CreateInstance<SpriteAnimSet>();
            set.clips = clips;
            typeof(SpriteAnimPlayer).GetField("spriteRenderer", Private).SetValue(player, renderer);
            typeof(SpriteAnimPlayer).GetField("set", Private).SetValue(player, set);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(visual);
            Object.DestroyImmediate(set);
            foreach (Sprite frame in frames) Object.DestroyImmediate(frame);
        }

        [TestCase(BossState.Dormant, false, 0)]
        [TestCase(BossState.Idle, false, 0)]
        [TestCase(BossState.Patrol, false, 0)]
        [TestCase(BossState.Chase, false, 0)]
        [TestCase(BossState.PhaseTransition, false, 0)]
        [TestCase(BossState.Telegraph, false, 2)]
        [TestCase(BossState.Active, false, 3)]
        [TestCase(BossState.Active, true, 1)]
        [TestCase(BossState.Recover, false, 4)]
        [TestCase(BossState.Staggered, false, 6)]
        [TestCase(BossState.Dead, false, 7)]
        public void StateMapsToClipAndPlaysSyntheticSet(BossState state, bool moving, int expectedFrame)
        {
            animator.PlayState(state, 1.6f, moving);

            Assert.AreEqual(frames[expectedFrame], visual.GetComponent<SpriteRenderer>().sprite);
        }

        [Test]
        public void MissingClipDoesNotReplaceExistingSprite()
        {
            var renderer = visual.GetComponent<SpriteRenderer>();
            renderer.sprite = frames[5];
            set.clips = new SpriteAnimClip[0];

            animator.PlayState(BossState.Telegraph, 0.8f);

            Assert.AreEqual(frames[5], renderer.sprite);
        }

        [Test]
        public void HurtClipReturnsToCurrentBossStateWhenItFinishes()
        {
            animator.PlayState(BossState.Recover, 1.6f);

            animator.PlayHurt();
            Assert.AreEqual(frames[5], visual.GetComponent<SpriteRenderer>().sprite);

            visual.GetComponent<SpriteAnimPlayer>().Advance(0.2f);

            Assert.AreEqual(frames[4], visual.GetComponent<SpriteRenderer>().sprite);
        }

        [TestCase(BossState.Patrol, BossMoveType.Stationary, "", "walk")]
        [TestCase(BossState.Chase, BossMoveType.Stationary, "", "walk")]
        [TestCase(BossState.Telegraph, BossMoveType.Slam, "ground_slam", "slam_windup")]
        [TestCase(BossState.Active, BossMoveType.Slam, "ground_slam", "slam_impact")]
        [TestCase(BossState.Telegraph, BossMoveType.Stationary, "shield_bash", "bash_windup")]
        [TestCase(BossState.Active, BossMoveType.Stationary, "shield_bash", "bash_hit")]
        [TestCase(BossState.Active, BossMoveType.Charge, "shield_charge", "charge")]
        public void HeavyBossStatesSelectSpecificClip(BossState state, BossMoveType movement, string id, string clip)
        {
            var attack = ScriptableObject.CreateInstance<BossAttack>();
            attack.movement = movement;
            attack.id = id;
            try
            {
                Assert.AreEqual(clip, BossAnimator.ClipFor(state, movement == BossMoveType.Charge, attack));
            }
            finally { Object.DestroyImmediate(attack); }
        }

        [Test]
        public void MissingHeavyBossClipFallsBackToGenericClip()
        {
            var attack = ScriptableObject.CreateInstance<BossAttack>();
            attack.id = "shield_bash";
            try
            {
                animator.PlayState(BossState.Telegraph, 0.8f, false, attack);
                Assert.AreEqual(frames[2], visual.GetComponent<SpriteRenderer>().sprite);
            }
            finally { Object.DestroyImmediate(attack); }
        }

        [Test]
        public void AvailableHeavyBossClipPlaysSpecificSprite()
        {
            var attack = ScriptableObject.CreateInstance<BossAttack>();
            attack.id = "shield_bash";
            set.clips = set.clips.Concat(new[]
            {
                new SpriteAnimClip { name = "bash_windup", frames = new[] { frames[5] }, fps = 12f }
            }).ToArray();
            try
            {
                animator.PlayState(BossState.Telegraph, 0.8f, false, attack);
                Assert.AreEqual(frames[5], visual.GetComponent<SpriteRenderer>().sprite);
            }
            finally { Object.DestroyImmediate(attack); }
        }
    }
}
