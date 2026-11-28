using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Nero portresi ve taş tablet çerçevesiyle kısa diyalog satırı gösterir.</summary>
    public sealed class NeroDialogueView : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] Image portrait;
        [SerializeField] TMP_Text speaker;
        [SerializeField] TMP_Text line;
        [SerializeField] float fadeDuration = 0.16f;
        Coroutine fadeRoutine;

        public void Show(string text)
        {
            if (line != null) line.text = text ?? string.Empty;
            gameObject.SetActive(true);
            if (group != null) { group.interactable = true; group.blocksRaycasts = true; }
            Fade(1f);
        }

        public void Hide() => Fade(0f);

        void Fade(float target)
        {
            if (group == null) return;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(Animate(target));
        }

        IEnumerator Animate(float target)
        {
            float start = group.alpha;
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(start, target, fadeDuration <= 0f ? 1f : elapsed / fadeDuration);
                yield return null;
            }
            group.alpha = target;
            group.interactable = target > 0f;
            group.blocksRaycasts = target > 0f;
            if (target <= 0f) gameObject.SetActive(false);
            fadeRoutine = null;
        }
    }
}
