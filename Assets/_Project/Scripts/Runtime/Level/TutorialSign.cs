using TMPro;
using Game.Player;
using UnityEngine;

namespace Game.Level
{
    /// <summary>Yakındaki oyuncuya dünya uzayında ipucu gösteren tabela.</summary>
    public sealed class TutorialSign : MonoBehaviour
    {
        [SerializeField] string message = "Sag tik: kanca";
        [SerializeField] float radius = 3f;
        [SerializeField] float fadeSpeed = 3f;
        [SerializeField] TextMeshPro label;

        PlayerMotor player;
        SpriteRenderer[] signRenderers;
        float searchRemaining;
        float alpha;

        void Awake()
        {
            signRenderers = GetComponentsInChildren<SpriteRenderer>();
            if (label == null) label = GetComponentInChildren<TextMeshPro>();
            if (label != null) label.text = message;
            ApplyAlpha();
        }

        void Update()
        {
            if (player == null)
            {
                searchRemaining -= Time.deltaTime;
                if (searchRemaining <= 0f)
                {
                    player = FindFirstObjectByType<PlayerMotor>();
                    searchRemaining = 1f;
                }
            }

            bool inRange = player != null && TutorialSignVisibility.IsInRange(transform.position, player.Position, radius);
            alpha = TutorialSignVisibility.StepAlpha(alpha, inRange, fadeSpeed, Time.deltaTime);
            ApplyAlpha();
        }

        void ApplyAlpha()
        {
            for (int i = 0; i < signRenderers.Length; i++)
            {
                Color color = signRenderers[i].color;
                color.a = alpha;
                signRenderers[i].color = color;
            }
            if (label != null)
            {
                Color color = label.color;
                color.a = alpha;
                label.color = color;
            }
        }
    }
}
