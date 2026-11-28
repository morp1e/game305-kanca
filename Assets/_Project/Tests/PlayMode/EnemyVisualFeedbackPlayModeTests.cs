using System.Collections;
using System.Reflection;
using Game.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class EnemyVisualFeedbackPlayModeTests
    {
        GameObject enemy;
        EnemyVisualFeedback feedback;
        EnemyVisualFeedbackTuning tuning;
        SpriteRenderer sprite;
        Collider2D collider;

        [UnityTest]
        public IEnumerator HitFlashAndSpriteShakeStayBoundedWithoutMovingCollider()
        {
            enemy = new GameObject("EnemyFeedbackTest", typeof(Rigidbody2D), typeof(BoxCollider2D));
            enemy.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            collider = enemy.GetComponent<Collider2D>();
            var visual = new GameObject("Visual");
            visual.transform.SetParent(enemy.transform, false);
            sprite = visual.AddComponent<SpriteRenderer>();
            var texture = new Texture2D(2, 2);
            sprite.sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(.5f, .5f));
            sprite.color = new Color(.45f, .45f, .45f, 1f);
            enemy.AddComponent<EnemyHealth>();
            feedback = enemy.AddComponent<EnemyVisualFeedback>();
            tuning = ScriptableObject.CreateInstance<EnemyVisualFeedbackTuning>();
            typeof(EnemyVisualFeedback).GetField("tuning", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(feedback, tuning);
            Vector3 colliderPosition = collider.bounds.center;
            Color baseColor = sprite.color;

            typeof(EnemyVisualFeedback).GetMethod("OnSwordHit", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(feedback, new object[] { (Vector2)enemy.transform.position, Vector2.right, false });
            yield return null;

            float shake = Vector3.Distance(visual.transform.localPosition, Vector3.zero);
            Assert.That(shake, Is.LessThanOrEqualTo(.0351f), "hit shake inspector sınırını aşmamalı");
            Assert.That(collider.bounds.center, Is.EqualTo(colliderPosition), "görsel tepki collider konumunu değiştirmemeli");
            Assert.That(sprite.color, Is.Not.EqualTo(baseColor), "isabet anında flaş görünmeli");

            yield return new WaitForSecondsRealtime(.08f);
            Assert.That(sprite.color, Is.EqualTo(baseColor), "flaş kısa süre içinde temel renge dönmeli");
            yield return new WaitForSecondsRealtime(.04f);
            Assert.That(Vector3.Distance(visual.transform.localPosition, Vector3.zero), Is.LessThan(.001f));
            Assert.That(collider.bounds.center, Is.EqualTo(colliderPosition));
            Object.Destroy(texture);
            Object.Destroy(sprite.sprite);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (enemy != null) Object.Destroy(enemy);
            if (tuning != null) Object.Destroy(tuning);
            yield return null;
        }
    }
}
