#if UNITY_EDITOR
using System.Collections;
using System.Text;
using Game.Level;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class PlayerHazardReturnScenePlayModeTests
    {
        const string LevelPath = "Assets/_Project/Scenes/Levels/Level_01.unity";
        Scene originalScene;
        Scene levelScene;

        [SetUp]
        public void SaveTestScene() => originalScene = SceneManager.GetActiveScene();

        [UnityTearDown]
        public IEnumerator RestoreTestScene()
        {
            if (levelScene.IsValid() && levelScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(levelScene);
            if (originalScene.IsValid() && originalScene.isLoaded)
                SceneManager.SetActiveScene(originalScene);
        }

        [UnityTest]
        public IEnumerator Level01_QaCaptureMovement_LogsAndKeepsJohnVisibleAfterSpikeReturn()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(LevelPath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            levelScene = SceneManager.GetSceneByPath(LevelPath);
            SceneManager.SetActiveScene(levelScene);
            yield return new WaitForFixedUpdate();

            PlayerMotor motor = FindInLevelScene<PlayerMotor>();
            Assert.That(motor, Is.Not.Null);
            PlayerHealth health = motor.GetComponent<PlayerHealth>();
            RespawnController respawn = motor.GetComponent<RespawnController>();
            Rigidbody2D body = motor.GetComponent<Rigidbody2D>();
            Camera camera = FindInLevelScene<Camera>();
            AssertCameraTracksPlayer(camera, motor);
            PlayerInputReader input = motor.GetComponent<PlayerInputReader>();
            Assert.That(input, Is.Not.Null);
            float initialHealth = health.CurrentHealth;

            body.position = new Vector2(181.5f, 5f);
            body.transform.position = body.position;
            body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            input.SetMoveXOverride(1f);
            Debug.Log($"RESPAWN_QA_BEGIN player={motor.transform.position} camera={camera.transform.position} health={health.CurrentHealth}");

            bool sawReturn = false;
            int frame = 0;
            float timeout = Time.time + 3f;
            while (Time.time < timeout && !sawReturn)
            {
                yield return new WaitForFixedUpdate();
                sawReturn |= respawn.IsReturning;
                if (frame++ % 3 == 0)
                    DumpPlayerRenderers(frame, "qa_capture_akisi", motor.transform, camera);
            }
            Assert.That(health.CurrentHealth, Is.LessThan(initialHealth),
                "QaCaptureRunner başlangıç konumu ve sağ hareketi spike hasarı üretmedi.");
            Assert.That(sawReturn, Is.True, "QaCaptureRunner akışında gerçek hazard dönüşü başlamadı.");

            while (respawn.IsReturning && Time.time < timeout)
            {
                DumpPlayerRenderers(frame++, "qa_return", motor.transform, camera);
                yield return new WaitForFixedUpdate();
            }
            input.SetMoveXOverride(null);
            motor.Velocity = Vector2.zero;
            float visibleSince = Time.time;
            while (Time.time - visibleSince < .5f)
            {
                DumpPlayerRenderers(frame++, "qa_donus_sonrasi", motor.transform, camera);
                yield return new WaitForFixedUpdate();
            }

            LogContext("qa_donus_0_5sn", motor, respawn, camera);
            SpriteRenderer john = motor.transform.Find("Visual")?.GetComponent<SpriteRenderer>();
            Assert.That(john != null && john.enabled && john.gameObject.activeInHierarchy && john.sprite != null, Is.True,
                "Gerçek QaCaptureRunner hareket akışından 0,5 sn sonra John görünür gövde renderer'ına sahip olmalı.");
            Assert.That(EffectiveAlpha(john), Is.GreaterThanOrEqualTo(.9f));
            Assert.That(GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera), john.bounds), Is.True);
            string clip = motor.GetComponentInChildren<PlayerAnimDriver>(true)?.ActiveClipName;
            Assert.That(clip == "idle" || clip == "fall", Is.True,
                "Spike dönüşünden sonra John idle veya fall klibine dönmeli.");
        }

        [UnityTest]
        public IEnumerator Level01_HazardReturn_LogsRenderersEveryFrameAndRestoresJohn()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(LevelPath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            levelScene = SceneManager.GetSceneByPath(LevelPath);
            SceneManager.SetActiveScene(levelScene);
            yield return new WaitForFixedUpdate();

            PlayerMotor motor = FindInLevelScene<PlayerMotor>();
            Assert.That(motor, Is.Not.Null, "Level_01 gerçek PlayerMotor bulunamadı.");
            PlayerHealth health = motor.GetComponent<PlayerHealth>();
            RespawnController respawn = motor.GetComponent<RespawnController>();
            Rigidbody2D body = motor.GetComponent<Rigidbody2D>();
            Camera camera = FindInLevelScene<Camera>();
            Assert.That(health, Is.Not.Null);
            Assert.That(respawn, Is.Not.Null);
            Assert.That(body, Is.Not.Null);
            Assert.That(camera, Is.Not.Null);
            AssertCameraTracksPlayer(camera, motor);

            HazardRespawnZone zone = FindInLevelScene<HazardRespawnZone>();
            Hazard hazard = FindInLevelScene<Hazard>();
            Assert.That(zone, Is.Not.Null, "Level_01 HazardRespawnZone bulunamadı.");
            Assert.That(hazard, Is.Not.Null, "Level_01 spike Hazard bulunamadı.");
            LogContext("başlangıç", motor, respawn, camera);

            motor.ExternalControl = true;
            Place(body, zone.transform.position + Vector3.up * .5f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Bounds spikeBounds = hazard.GetComponent<Collider2D>().bounds;
            Place(body, spikeBounds.center + Vector3.up * .9f);
            yield return new WaitForFixedUpdate();
            Assert.That(respawn.IsReturning, Is.True,
                "Oyuncu spike prefab'ına dokundu ancak gerçek hazard dönüşü başlamadı.");

            float returnStarted = Time.time;
            int frame = 0;
            while (respawn.IsReturning && Time.time - returnStarted < 2f)
            {
                DumpPlayerRenderers(frame++, "dönüşte", motor.transform, camera);
                yield return new WaitForFixedUpdate();
            }
            Assert.That(respawn.IsReturning, Is.False, "Gerçek hazard dönüşü zamanında tamamlanmadı.");
            motor.ExternalControl = true;
            motor.Velocity = Vector2.zero;

            float healthAfterReturn = health.CurrentHealth;
            Place(body, spikeBounds.center + Vector3.up * .9f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(respawn.IsReturning, Is.False,
                "Dokunulmazlık süresinde spike'a tekrar temas dönüşü yeniden başlatmamalı.");
            Assert.That(health.CurrentHealth, Is.EqualTo(healthAfterReturn),
                "Dokunulmazlık süresindeki spike teması tekrar hasar vermemeli.");
            motor.ExternalControl = true;
            motor.Velocity = Vector2.zero;

            float visibleSince = Time.time;
            while (Time.time - visibleSince < .5f)
            {
                DumpPlayerRenderers(frame++, "dönüşten_sonra", motor.transform, camera);
                yield return new WaitForFixedUpdate();
            }
            LogContext("dönüşten_0_5sn_sonra", motor, respawn, camera);

            SpriteRenderer john = motor.transform.Find("Visual")?.GetComponent<SpriteRenderer>();
            Assert.That(john, Is.Not.Null, "Gerçek Player/Visual gövde SpriteRenderer bulunamadı.");
            Assert.That(john.enabled && john.gameObject.activeInHierarchy, Is.True,
                "Gerçek Level_01 dönüşünden 0,5 sn sonra John renderer etkin değil.");
            Assert.That(john.sprite, Is.Not.Null, "John gövdesinin sprite'ı boş.");
            Assert.That(EffectiveAlpha(john), Is.GreaterThanOrEqualTo(.9f),
                "John gövdesinin renderer/material etkin alfası 0,9'dan düşük.");
            Assert.That(GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera), john.bounds),
                Is.True, "John gövdesinin bounds'u kameranın görüş alanı dışında.");
            Assert.That(hazard.GetComponent<Collider2D>().bounds.Contains(motor.transform.position), Is.False,
                "Oyuncu spike alanından gerçek dönüşten sonra çıkmış olmalı.");
            Assert.That(Time.time - returnStarted, Is.GreaterThanOrEqualTo(.5f));
        }

        T FindInLevelScene<T>() where T : Component
        {
            foreach (GameObject root in levelScene.GetRootGameObjects())
            {
                T component = root.GetComponentInChildren<T>();
                if (component != null) return component;
            }
            return null;
        }

        void AssertCameraTracksPlayer(Camera camera, PlayerMotor motor)
        {
            Assert.That(camera, Is.Not.Null, "Level_01 ana kamera bulunamadı.");
            Assert.That(camera.CompareTag("MainCamera"), Is.True, "Level_01 ana kamera seçilmedi.");
            CinemachineCamera followCamera = FindInLevelScene<CinemachineCamera>();
            Assert.That(followCamera, Is.Not.Null, "Level_01 takip kamerası bulunamadı.");
            Assert.That(followCamera.Follow, Is.EqualTo(motor.transform),
                "Level_01 takip kamerası seçilen sahne Player'ını izlemiyor.");
        }

        static void Place(Rigidbody2D body, Vector3 position)
        {
            body.position = position;
            body.transform.position = position;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            Physics2D.SyncTransforms();
        }

        static float EffectiveAlpha(SpriteRenderer renderer)
        {
            float alpha = renderer.color.a;
            Material material = renderer.sharedMaterial;
            if (material != null)
            {
                if (material.HasProperty("_Color")) alpha *= material.GetColor("_Color").a;
                else if (material.HasProperty("_BaseColor")) alpha *= material.GetColor("_BaseColor").a;
            }
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            int colorId = Shader.PropertyToID("_Color");
            int baseColorId = Shader.PropertyToID("_BaseColor");
            if (block.HasColor(colorId)) alpha *= block.GetColor(colorId).a;
            else if (block.HasColor(baseColorId)) alpha *= block.GetColor(baseColorId).a;
            return alpha;
        }

        static void LogContext(string label, PlayerMotor motor, RespawnController respawn, Camera camera)
        {
            Vector3 viewport = camera.WorldToViewportPoint(motor.transform.position);
            Debug.Log($"RESPAWN_DIAG {label} time={Time.time:F3} unscaled={Time.unscaledTime:F3} timeScale={Time.timeScale:F3} fixed={Time.fixedTime:F3} player={motor.transform.position} visualActive={motor.transform.Find("Visual")?.gameObject.activeInHierarchy} returning={respawn.IsReturning} dead={respawn.IsDead} camera={camera.transform.position} pixelRect={camera.pixelRect} playerViewport={viewport} clip={motor.GetComponentInChildren<PlayerAnimDriver>(true)?.ActiveClipName}");
        }

        static void DumpPlayerRenderers(int frame, string phase, Transform root, Camera camera)
        {
            Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                var line = new StringBuilder(256);
                string path = RelativePath(root, renderer.transform);
                line.Append("RESPAWN_RENDER frame=").Append(frame).Append(" phase=").Append(phase)
                    .Append(" path=").Append(path)
                    .Append(" enabled=").Append(renderer.enabled)
                    .Append(" active=").Append(renderer.gameObject.activeInHierarchy)
                    .Append(" pos=").Append(renderer.transform.position)
                    .Append(" scale=").Append(renderer.transform.lossyScale)
                    .Append(" bounds=").Append(renderer.bounds)
                    .Append(" inCamera=").Append(GeometryUtility.TestPlanesAABB(planes, renderer.bounds));
                if (renderer is SpriteRenderer spriteRenderer)
                {
                    line.Append(" alpha=").Append(spriteRenderer.color.a)
                        .Append(" sprite=").Append(spriteRenderer.sprite != null ? spriteRenderer.sprite.name : "<null>")
                        .Append(" sorting=").Append(SortingLayer.IDToName(spriteRenderer.sortingLayerID))
                        .Append('/').Append(spriteRenderer.sortingOrder);
                }
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    line.Append(" material[").Append(i).Append("]=").Append(material != null ? material.name : "<null>");
                    if (material != null)
                    {
                        if (material.HasProperty("_Color")) line.Append(" matAlpha=").Append(material.GetColor("_Color").a);
                        else if (material.HasProperty("_BaseColor")) line.Append(" matAlpha=").Append(material.GetColor("_BaseColor").a);
                    }
                }
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                line.Append(" propertyBlockEmpty=").Append(block.isEmpty);
                if (!block.isEmpty)
                {
                    line.Append(" blockColor=").Append(block.GetColor("_Color"))
                        .Append(" blockBaseColor=").Append(block.GetColor("_BaseColor"));
                }
                Debug.Log(line.ToString());
            }
            Vector3 cameraPlayer = camera.WorldToViewportPoint(root.position);
            Debug.Log($"RESPAWN_FRAME frame={frame} phase={phase} time={Time.time:F3} unscaled={Time.unscaledTime:F3} timeScale={Time.timeScale:F3} player={root.position} viewport={cameraPlayer} cameraRect={camera.pixelRect}");
        }

        static string RelativePath(Transform root, Transform item)
        {
            string path = item.name;
            while (item.parent != null && item.parent != root)
            {
                item = item.parent;
                path = item.name + "/" + path;
            }
            return root.name + "/" + path;
        }
    }
}
#endif
