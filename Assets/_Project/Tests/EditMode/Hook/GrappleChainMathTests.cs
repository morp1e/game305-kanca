using Game.Feedback;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Hook
{
    public class GrappleChainMathTests
    {
        [Test]
        public void Compute_ReturnsMidpointAndDistance()
        {
            GrappleChainMath.Compute(new Vector2(2f, 4f), new Vector2(8f, 12f), out var center, out _, out var length);

            Assert.That(center.x, Is.EqualTo(5f).Within(0.001f));
            Assert.That(center.y, Is.EqualTo(8f).Within(0.001f));
            Assert.That(length, Is.EqualTo(10f).Within(0.001f));
        }

        [TestCase(1f, 0f, 0f)]
        [TestCase(0f, 1f, 90f)]
        [TestCase(-1f, 0f, 180f)]
        [TestCase(1f, 1f, 45f)]
        [TestCase(0f, -1f, -90f)]
        [TestCase(-1f, -1f, -135f)]
        [TestCase(1f, -1f, -45f)]
        public void Compute_ReturnsAngleFromPositiveX(float x, float y, float expectedAngle)
        {
            GrappleChainMath.Compute(Vector2.zero, new Vector2(x, y), out _, out var angle, out _);

            Assert.That(angle, Is.EqualTo(expectedAngle).Within(0.001f));
        }

        [Test]
        public void ComputePivotOffset_AccountsForNonCenterPivot()
        {
            var offset = GrappleChainMath.ComputePivotOffset(
                new Vector2(75f, 10f),
                new Vector2(100f, 40f),
                new Vector2(8f, 6f));

            Assert.That(offset.x, Is.EqualTo(2f).Within(0.001f));
            Assert.That(offset.y, Is.EqualTo(-1.5f).Within(0.001f));
        }

        [Test]
        public void Compute_ZeroLengthReturnsZeroDistance()
        {
            GrappleChainMath.Compute(new Vector2(3f, -2f), new Vector2(3f, -2f), out var center, out var angle, out var length);

            Assert.That(center, Is.EqualTo(new Vector2(3f, -2f)));
            Assert.That(angle, Is.EqualTo(0f).Within(0.001f));
            Assert.That(length, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void CurvePoint_PinsEndsAndBendsMiddle()
        {
            Vector2 a = Vector2.zero, b = new Vector2(4f, 0f);
            Assert.That(Vector2.Distance(GrappleChainMath.CurvePoint(a, b, 0f, 0.2f, 1.5f, 0.3f, 0.4f), a), Is.LessThan(1e-4f));
            Assert.That(Vector2.Distance(GrappleChainMath.CurvePoint(a, b, 1f, 0.2f, 1.5f, 0.3f, 0.4f), b), Is.LessThan(1e-4f));
            Vector2 sagged = GrappleChainMath.CurvePoint(a, b, 0.5f, 0f, 1f, 0f, 0.4f);
            Assert.That(sagged.y, Is.EqualTo(-0.4f).Within(1e-4f), "geri dönüşte zincir ortası sarkmalı");
            Vector2 taut = GrappleChainMath.CurvePoint(a, b, 0.5f, 0f, 1f, 0f, 0f);
            Assert.That(taut, Is.EqualTo(new Vector2(2f, 0f)), "gergin zincir düz olmalı");
            Vector2 waved = GrappleChainMath.CurvePoint(a, b, 0.25f, 0.2f, 1f, 0f, 0f);
            Assert.That(Mathf.Abs(waved.y), Is.GreaterThan(0.1f), "atış dalgası zinciri yana bükmeli");
        }

        [Test]
        public void LinkCount_ShrinksAsChainShortens()
        {
            const float spacing = 8f / 16f;
            Assert.That(GrappleChainMath.LinkCount(0f, spacing), Is.EqualTo(0));
            Assert.That(GrappleChainMath.LinkCount(4f, spacing), Is.EqualTo(8));
            Assert.That(GrappleChainMath.LinkCount(2f, spacing), Is.LessThan(GrappleChainMath.LinkCount(4f, spacing)));
            Assert.That(GrappleChainMath.LinkCount(0.1f, spacing), Is.EqualTo(1));
        }

        [Test]
        public void SpriteSocketWorld_MirrorsWithFlipX()
        {
            var texture = new Texture2D(64, 64);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0f), 16f);
            var go = new GameObject("SocketTest");
            try
            {
                go.transform.position = new Vector3(1f, 2f, 0f);
                Vector2 right = GrappleChainMath.SpriteSocketWorld(go.transform, sprite, new Vector2(48f, 32f), false);
                Vector2 left = GrappleChainMath.SpriteSocketWorld(go.transform, sprite, new Vector2(48f, 32f), true);
                Assert.That(Vector2.Distance(right, new Vector2(2f, 4f)), Is.LessThan(1e-4f));
                Assert.That(Vector2.Distance(left, new Vector2(0f, 4f)), Is.LessThan(1e-4f));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void Visual_CreatesPointFilteredTiledPlaceholderWithoutHook()
        {
            var gameObject = new GameObject("GrappleChainVisualTest");
            try
            {
                var visual = gameObject.AddComponent<GrappleChainVisual>();
                visual.EnsureRenderer();
                var renderer = gameObject.GetComponentInChildren<SpriteRenderer>();

                Assert.That(renderer, Is.Not.Null);
                Assert.That(renderer.drawMode, Is.EqualTo(SpriteDrawMode.Tiled));
                Assert.That(renderer.tileMode, Is.EqualTo(SpriteTileMode.Continuous));
                Assert.That(renderer.sprite, Is.Not.Null);
                Assert.That(renderer.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(renderer.sprite.texture.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }
    }
}
