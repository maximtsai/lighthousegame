using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Day 5's dream, played over the bedroom before he wakes: she's asleep beside him, peaceful, and
/// then she's a rotting corpse. The images come in as plain sprites (BedroomMiscLogic), so this
/// works with placeholder art and takes the final art without code changes.
///
/// Day 8's dream picks up from it (PlayDay8): her bed is empty, something is under his, and the
/// scare is red light flooding the room. With no art for her hand or her eyes yet, the red is the
/// whole scare; give it a sprite and that shows instead.
/// </summary>
public class Day5Dream : MonoBehaviour
{
    // Above Navigation's blackout (10) so the new-day fade-in happens unseen underneath, and under
    // the dialogue box (100) so the dream's line still shows
    private const int SortingOrder = 90;
    private const string ScareSound = "camborne_jumpscare";

    private Image black;
    private Image sleeping;
    private Image corpse;
    private Image red;
    private Action onWake;
    private string[] lines = { "She looks peaceful." };
    private string seenKey = Day5.DreamSeenKey;

    public static void Play(Sprite sleepingSprite, Sprite corpseSprite, Action onWake)
    {
        GameObject root = new GameObject("Day5Dream");
        Day5Dream dream = root.AddComponent<Day5Dream>();
        dream.onWake = onWake;
        dream.Build(sleepingSprite, corpseSprite);
        dream.StartCoroutine(dream.DreamRoutine());
    }

    // Day 8: the empty bed in the dark, then the red. scareSprite is optional (her face peeking up
    // from under the bed, once it's drawn).
    public static void PlayDay8(Sprite emptyBedSprite, Sprite scareSprite, Action onWake)
    {
        GameObject root = new GameObject("Day8Dream");
        Day5Dream dream = root.AddComponent<Day5Dream>();
        dream.onWake = onWake;
        dream.lines = new string[]
        {
            "Her bed is empty.",
            "Something's breathing.## Under mine."
        };
        dream.seenKey = Day8.DreamSeenKey;
        dream.Build(emptyBedSprite, scareSprite);
        dream.red = dream.CreateImage("red", null, Vector2.zero, Vector2.one);
        dream.red.color = new Color(0.75f, 0.02f, 0.02f, 0f);
        // Under her face if there is one, so the red pours out around it
        dream.red.transform.SetSiblingIndex(dream.corpse.transform.GetSiblingIndex());
        dream.StartCoroutine(dream.DreamRoutine());
    }

    private void Build(Sprite sleepingSprite, Sprite corpseSprite)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        gameObject.AddComponent<GraphicRaycaster>();

        black = CreateImage("black", null, Vector2.zero, Vector2.one);
        black.color = Color.black;
        // Swallows UI clicks while the dream is on
        black.raycastTarget = true;

        // Her asleep, in the middle of the dark
        sleeping = CreateImage("sleeping", sleepingSprite, new Vector2(0.15f, 0.2f), new Vector2(0.85f, 0.8f));
        sleeping.preserveAspect = true;
        SetAlpha(sleeping, 0f);

        // The corpse up close: as wide as the screen, top-aligned, running off the bottom
        corpse = CreateImage("corpse", corpseSprite, new Vector2(0f, 1f), new Vector2(1f, 1f));
        corpse.rectTransform.pivot = new Vector2(0.5f, 1f);
        if (corpseSprite != null)
        {
            AspectRatioFitter fitter = corpse.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fitter.aspectRatio = corpseSprite.rect.width / corpseSprite.rect.height;
        }
        corpse.enabled = false;
    }

    private Image CreateImage(string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject imageObject = new GameObject(name);
        imageObject.transform.SetParent(transform, false);
        RectTransform rect = imageObject.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = imageObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private IEnumerator DreamRoutine()
    {
        // Keep the room behind it from taking clicks or panning about
        GameState.Set("minigame_open", true);

        yield return new WaitForSeconds(0.8f);
        yield return Fade(sleeping, 0f, 1f, 1.5f);
        yield return new WaitForSeconds(0.8f);

        bool lineDone = false;
        Dialogue line = DialogueManager.ShowDialogueFromText(lines);
        line.onDialogueEnd.AddListener(() => lineDone = true);
        while (!lineDone)
            yield return null;

        // Let the quiet sit a moment
        yield return new WaitForSeconds(1.2f);

        sleeping.enabled = false;
        corpse.enabled = corpse.sprite != null;
        if (red != null)
            SetAlpha(red, 0.85f);
        MessageBus.Instance.Publish("PlaySound", ScareSound);
        // Seen once, seen for good: the morning save is otherwise from before the dream
        GameState.Set(seenKey, true);
        SaveManager.SaveFlag(seenKey, true);
        yield return Shake(red != null && corpse.sprite == null ? red.rectTransform : corpse.rectTransform, 0.7f, 14f);

        // Snap awake
        corpse.enabled = false;
        if (red != null)
            red.enabled = false;
        yield return new WaitForSeconds(0.8f);
        yield return Fade(black, 1f, 0f, 1.2f);

        GameState.Set("minigame_open", false);
        Action wake = onWake;
        Destroy(gameObject);
        wake?.Invoke();
    }

    private static IEnumerator Shake(RectTransform rect, float duration, float strength)
    {
        Vector2 origin = rect.anchoredPosition;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float falloff = 1f - t / duration;
            rect.anchoredPosition = origin + UnityEngine.Random.insideUnitCircle * strength * falloff;
            yield return null;
        }
        rect.anchoredPosition = origin;
    }

    private static IEnumerator Fade(Image image, float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            SetAlpha(image, Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        SetAlpha(image, to);
    }

    private static void SetAlpha(Image image, float alpha)
    {
        Color c = image.color;
        c.a = alpha;
        image.color = c;
    }
}
