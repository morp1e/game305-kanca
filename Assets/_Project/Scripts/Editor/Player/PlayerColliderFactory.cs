#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Player
{
    /// <summary>John v0.7 collider ölçüsünü oyuncu prefablarına uygular.</summary>
    public static class PlayerColliderFactory
    {
        static readonly string[] PrefabPaths =
        {
            "Assets/_Project/Prefabs/Player.prefab",
            "Assets/_Project/Prefabs/PlayerRig.prefab"
        };

        [MenuItem("Tools/Necrosword/Content/Oyuncu v0.7 Collider'ını Kur")]
        public static void Build()
        {
            foreach (string path in PrefabPaths)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) throw new FileNotFoundException("Oyuncu prefabı bulunamadı", path);
                try
                {
                    CapsuleCollider2D collider = root.GetComponentInChildren<CapsuleCollider2D>(true);
                    if (collider == null)
                        throw new System.InvalidOperationException("CapsuleCollider2D bulunamadı: " + path);
                    collider.direction = CapsuleDirection2D.Vertical;
                    collider.size = new Vector2(0.8f, 1.9f);
                    collider.offset = Vector2.zero;
                    Transform visual = collider.transform.Find("Visual");
                    if (visual != null)
                    {
                        Vector3 visualPosition = visual.localPosition;
                        visualPosition.y = collider.offset.y - collider.size.y * 0.5f;
                        visual.localPosition = visualPosition;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[PlayerColliderFactory] Player ve PlayerRig collider ölçüsü 0.8 × 1.9 karoya ayarlandı.");
        }
    }
}
#endif
