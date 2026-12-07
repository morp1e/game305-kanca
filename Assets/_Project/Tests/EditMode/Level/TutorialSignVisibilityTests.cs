using Game.Level;
using Game.Editor.Level;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.Level
{
    public class TutorialSignVisibilityTests
    {
        [Test]
        public void Range_UsesRadiusAndFadeMovesTowardTarget()
        {
            Assert.That(TutorialSignVisibility.IsInRange(Vector2.zero, new Vector2(3f, 0f), 3f), Is.True);
            Assert.That(TutorialSignVisibility.IsInRange(Vector2.zero, new Vector2(3.1f, 0f), 3f), Is.False);
            Assert.That(TutorialSignVisibility.StepAlpha(0f, true, 2f, 0.25f), Is.EqualTo(0.5f));
            Assert.That(TutorialSignVisibility.StepAlpha(1f, false, 2f, 0.25f), Is.EqualTo(0.5f));
        }

        [Test]
        public void RealPrefab_BoardClearsPlayerAndPostSupportsIt()
        {
            const string prefabPath = "Assets/_Project/Prefabs/Environment/TutorialSign.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(prefab, Is.Not.Null, $"Tabela prefabı bulunamadı: {prefabPath}");
            GameObject sign = Object.Instantiate(prefab);
            try
            {
                Transform board = sign.transform.Find("BoardMount/Board");
                Transform post = sign.transform.Find("Post");
                Transform message = sign.transform.Find("BoardMount/Message");
                Transform shadow = sign.transform.Find("BoardMount/MessageShadow");
                Assert.That(board, Is.Not.Null);
                Assert.That(post, Is.Not.Null);
                Assert.That(message, Is.Not.Null);
                Assert.That(shadow, Is.Not.Null);

                Bounds boardBounds = board.GetComponent<SpriteRenderer>().bounds;
                Bounds postBounds = post.GetComponent<SpriteRenderer>().bounds;
                Assert.That(boardBounds.min.y - sign.transform.position.y, Is.GreaterThanOrEqualTo(3f));
                Assert.That(postBounds.min.y, Is.LessThanOrEqualTo(sign.transform.position.y + 0.1f));
                Assert.That(postBounds.max.y, Is.GreaterThanOrEqualTo(boardBounds.min.y));
                Assert.That(message.parent, Is.SameAs(board.parent));
                Assert.That(shadow.parent, Is.SameAs(board.parent));
            }
            finally
            {
                Object.DestroyImmediate(sign);
            }
        }

        [Test]
        public void Level01_SignBoardsDoNotIntersectSolidTiles()
        {
            const string mapPath = "Assets/_Project/Data/Levels/Level_01.txt";
            const string prefabPath = "Assets/_Project/Prefabs/Environment/TutorialSign.prefab";
            TextAsset mapAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(mapPath);
            Assert.That(mapAsset, Is.Not.Null, $"Harita bulunamadı: {mapPath}");
            LevelMapData map = LevelMapParser.Parse(mapAsset.text);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(prefab, Is.Not.Null, $"Tabela prefabı bulunamadı: {prefabPath}");

            GameObject sign = Object.Instantiate(prefab);
            try
            {
                Transform board = sign.transform.Find("BoardMount/Board");
                Assert.That(board, Is.Not.Null, "Gerçek TutorialSign prefabında BoardMount/Board bulunamadı.");
                SpriteRenderer renderer = board.GetComponent<SpriteRenderer>();
                Assert.That(renderer, Is.Not.Null, "Tabela plakasında SpriteRenderer bulunamadı.");
                Bounds localBoardBounds = renderer.bounds;
                Assert.That(localBoardBounds.size.x, Is.InRange(3.6f, 14f), "Plaka genişliği prefabdan beklenen aralıkta olmalı.");
                TutorialSign tutorial = sign.GetComponent<TutorialSign>();
                Assert.That(tutorial, Is.Not.Null, "Tabela prefabında TutorialSign yok.");
                Assert.That(localBoardBounds.size.y, Is.GreaterThan(0f), "Plaka yüksekliği prefabdan ölçülebilmeli.");

                var foundSigns = new HashSet<int>();
                for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    char cell = LevelMapParser.GetCell(map, x, y);
                    if (cell < '1' || cell > '9') continue;

                    int signId = cell - '0';
                    foundSigns.Add(signId);
                    sign.transform.position = new Vector3(x + 0.5f, y, 0f);
                    // Tahta çalışma anında metne göre boyutlanır; gerçek mesajla ölçülür.
                    tutorial.ApplyMessage(map.Signs[signId]);
                    Bounds boardBounds = renderer.bounds;
                    for (int solidY = 0; solidY < map.Height; solidY++)
                    for (int solidX = 0; solidX < map.Width; solidX++)
                    {
                        char solid = LevelMapParser.GetCell(map, solidX, solidY);
                        if (solid != '#' && solid != 'X' && solid != '%' && solid != 'W') continue;

                        bool intersectsX = boardBounds.min.x < solidX + 1f && boardBounds.max.x > solidX;
                        bool intersectsY = boardBounds.min.y < solidY + 1f && boardBounds.max.y > solidY;
                        Assert.That(intersectsX && intersectsY, Is.False,
                            $"{signId} numaralı tabelanın plakası katı '{solid}' karosuna giriyor: tabela ({x},{y}), karo ({solidX},{solidY}), plaka {boardBounds}.");
                    }
                }

                Assert.That(foundSigns, Is.EquivalentTo(map.Signs.Keys), "Level_01.txt içindeki tabela rakamları ve @sign başlıkları eşleşmeli.");
                Assert.That(foundSigns, Is.Not.Empty, "Level_01.txt içinde en az bir tabela olmalı.");
            }
            finally
            {
                Object.DestroyImmediate(sign);
            }
        }
    }
}
