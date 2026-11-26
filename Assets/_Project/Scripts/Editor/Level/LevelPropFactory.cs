using Game.Level;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Level
{
    /// <summary>Kilise bölümünün yeni greybox öğelerini ve prefablarını üretir.</summary>
    public static class LevelPropFactory
    {
        const string ProjectRoot = "Assets/_Project";
        const string PrefabDir = ProjectRoot + "/Prefabs/Level";
        const string GreyboxDir = ProjectRoot + "/Art/Pixel/_Greybox";
        const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Tools/Kanca/Bolum Ogelerini Kur")]
        public static void BuildMenu()
        {
            EnsureFolder(ProjectRoot + "/Prefabs");
            EnsureFolder(PrefabDir);
            Sprite square = AssetDatabase.LoadAssetAtPath<Sprite>(GreyboxDir + "/greybox_square.png");
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            BuildCrumble(square);
            BuildBreakableWall(square);
            BuildTutorialSign(square, font);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void BuildCrumble(Sprite square)
        {
            GameObject root = new GameObject("CrumbleBlock") { layer = LayerMask.NameToLayer("Ground") };
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            GameObject visual = CreateSpriteChild(root.transform, "Visual", square,
                new Color(0.64f, 0.43f, 0.27f), Vector2.one, 0);
            CrumbleBlock block = root.AddComponent<CrumbleBlock>();
            Set(block, ("solidCollider", collider), ("visual", visual.transform), ("visualRenderer", visual.GetComponent<SpriteRenderer>()));
            SavePrefab(root, "CrumbleBlock");
        }

        static void BuildBreakableWall(Sprite square)
        {
            GameObject root = new GameObject("BreakableWall") { layer = LayerMask.NameToLayer("Ground") };
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            GameObject visual = CreateSpriteChild(root.transform, "Visual", square,
                new Color(0.39f, 0.41f, 0.43f), Vector2.one, 0);
            ParticleSystem debris = CreateDebris(root.transform);
            BreakableWall wall = root.AddComponent<BreakableWall>();
            Set(wall, ("solidCollider", collider), ("visual", visual.GetComponent<SpriteRenderer>()), ("debris", debris));
            SavePrefab(root, "BreakableWall");
        }

        static void BuildTutorialSign(Sprite square, TMP_FontAsset font)
        {
            GameObject root = new GameObject("TutorialSign");
            GameObject post = CreateSpriteChild(root.transform, "Post", square,
                new Color(0.37f, 0.23f, 0.13f), new Vector2(0.12f, 0.72f), 0);
            post.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            GameObject board = CreateSpriteChild(root.transform, "Board", square,
                new Color(0.55f, 0.34f, 0.19f), new Vector2(7.4f, 1.55f), 1);
            board.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            GameObject plate = CreateSpriteChild(root.transform, "ReadabilityPlate", square,
                new Color(0.08f, 0.07f, 0.12f, 0.86f), new Vector2(7.1f, 1.25f), 2);
            plate.transform.localPosition = new Vector3(0f, 0.8f, -0.01f);
            GameObject labelObject = new GameObject("Message");
            labelObject.transform.SetParent(root.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 0.8f, -0.02f);
            TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
            label.font = font;
            label.fontSize = 0.66f;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            label.color = new Color(0.96f, 0.92f, 0.82f);
            label.text = "Sag tik: kanca";
            label.rectTransform.sizeDelta = new Vector2(6.8f, 1.15f);
            label.sortingOrder = 3;
            TutorialSign sign = root.AddComponent<TutorialSign>();
            Set(sign, ("label", label));
            SavePrefab(root, "TutorialSign");
        }

        static ParticleSystem CreateDebris(Transform parent)
        {
            GameObject effect = new GameObject("Debris");
            effect.transform.SetParent(parent, false);
            ParticleSystem particles = effect.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.duration = 0.45f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.15f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.26f, 0.27f, 0.28f), new Color(0.52f, 0.53f, 0.54f));
            main.gravityModifier = 0.8f;
            var emission = particles.emission;
            emission.enabled = true;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
            var renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingOrder = 1;
            return particles;
        }

        static GameObject CreateSpriteChild(Transform parent, string name, Sprite sprite, Color color, Vector2 size, int order)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localScale = new Vector3(size.x, size.y, 1f);
            SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = Vector2.one;
            renderer.color = color;
            renderer.sortingOrder = order;
            return child;
        }

        static void Set(Object target, params (string name, Object value)[] values)
        {
            var serialized = new SerializedObject(target);
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(values[i].name);
                if (property != null) property.objectReferenceValue = values[i].value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        static void SavePrefab(GameObject root, string name)
        {
            EditorUtility.SetDirty(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
        }

        static void EnsureFolder(string path)
        {
            string current = "Assets";
            string[] parts = path.Substring("Assets/".Length).Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
