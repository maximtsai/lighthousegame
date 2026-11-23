using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Day 4: what he's carrying (a body up to the grave, or her up to Camborne's bed), as a strip along
/// the bottom of the screen like looking down at it. Unlike Day4Dock's own overlay it outlives the
/// pier, since he carries them on through other scenes. It hides on the overhead outdoors view, and
/// for good once he's put them down. It rides up above the dialogue box while one is open, and keeps
/// any scene arrow it covers drawn on top of it.
/// </summary>
public class Day4CarryStrip : MonoBehaviour
{
    private static Day4CarryStrip instance;
    private Image image;
    private Image black;
    private RectTransform arrowLayer;

    // The dialogue box is an opaque panel over the bottom of the screen, about as tall as the strip,
    // so while one is open the strip rides up to sit on top of it (box top, name tab included, as a
    // fraction of screen height: 126/360 in UI_dialogue_box.png).
    private const float DialogueLift = 0.35f;
    private const float LiftSpeed = 6f;
    private float lift;

    // Scene arrows are world sprites, and an overlay canvas always draws over the world, so the strip
    // would hide the way out (the pier's exit arrow sits right where the strip is). Arrows it covers
    // are copied into a layer just above it; the real arrow underneath still takes the click and
    // drives the hover sprite, which the copy follows.
    private InteractableObject[] arrows = new InteractableObject[0];
    private readonly System.Collections.Generic.List<Image> arrowCopies = new System.Collections.Generic.List<Image>();

    // Fades to black, does whileDark (picking something up or putting it down), holds, and fades back,
    // so the swap happens unseen. The black covers the scene, the strip and the hand but not the
    // dialogue box. Run it from a coroutine: yield return Day4CarryStrip.InDark(...).
    public static IEnumerator InDark(float fade, float hold, Action whileDark)
    {
        Ensure();
        Image black = instance.black;
        black.enabled = true;
        yield return Fade(black, 0f, 1f, fade);
        whileDark?.Invoke();
        yield return new WaitForSeconds(hold);
        yield return Fade(black, 1f, 0f, fade);
        black.enabled = false;
    }

    public static void Show(Sprite sprite)
    {
        if (sprite == null) return;
        Ensure();
        instance.image.sprite = sprite;
        instance.image.GetComponent<AspectRatioFitter>().aspectRatio = sprite.rect.width / sprite.rect.height;
        instance.image.enabled = true;
        instance.StopAllCoroutines();
        instance.StartCoroutine(instance.FadeIn(0.35f));
    }

    public static void Hide()
    {
        if (instance == null) return;
        instance.image.sprite = null;
        instance.image.enabled = false;
    }

    // A fade runs on whatever started it, so a scene change partway through (back to the main menu
    // from the pause menu) would leave the black up for good. No fade is meant to last across scenes.
    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FindArrows();
        if (black == null) return;
        black.enabled = false;
        black.color = new Color(0f, 0f, 0f, 0f);
    }

    // Outdoors is the overhead map, not his own eyes, so there's nothing in his arms to see there.
    // Also covers the carry ending some other way (the day reset from the menu).
    void Update()
    {
        bool visible = image.sprite != null && Day4Beach.ArmsFull
            && SceneManager.GetActiveScene().name != GameConsts.OUTDOORSSCENE;
        if (image.enabled != visible)
        {
            image.enabled = visible;
            // The strip is made on the first pickup, after the pier has loaded, so look then too
            if (visible) FindArrows();
        }

        float target = visible && DialogueManager.DialogueIsOpen() ? DialogueLift : 0f;
        lift = Mathf.MoveTowards(lift, target, LiftSpeed * DialogueLift * Time.unscaledDeltaTime);
        RectTransform rect = image.rectTransform;
        if (rect.anchorMin.y != lift)
        {
            rect.anchorMin = new Vector2(0f, lift);
            rect.anchorMax = new Vector2(1f, lift);
        }
    }

    // After every Update, so the copies sit where the arrows are this frame: the camera pans in
    // MouseCameraPan.Update, and a copy a frame behind would show a doubled edge along the strip.
    void LateUpdate()
    {
        int used = 0;
        Camera cam = Camera.main;
        if (image.enabled && cam != null)
        {
            Rect strip = ScreenRect(image.rectTransform);
            foreach (InteractableObject arrow in arrows)
            {
                if (arrow == null || !arrow.isActiveAndEnabled) continue;
                SpriteRenderer sr = arrow.GetComponent<SpriteRenderer>();
                if (sr == null || !sr.enabled || sr.sprite == null) continue;

                Bounds b = sr.bounds;
                Vector3 min = cam.WorldToScreenPoint(b.min);
                Vector3 max = cam.WorldToScreenPoint(b.max);
                Rect onScreen = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                if (!onScreen.Overlaps(strip)) continue;

                // The sprite's own size and turn, not its world box, so a rotated arrow copies true
                Transform t = arrow.transform;
                Vector3 scale = t.lossyScale;
                Vector2 worldSize = new Vector2(sr.sprite.bounds.size.x * Mathf.Abs(scale.x),
                                                sr.sprite.bounds.size.y * Mathf.Abs(scale.y));
                float pixelsPerUnit = cam.orthographic
                    ? cam.pixelHeight / (2f * cam.orthographicSize)
                    : onScreen.width / Mathf.Max(0.0001f, b.size.x);

                Image copy = ArrowCopy(used++);
                copy.sprite = sr.sprite;
                copy.color = sr.color;
                RectTransform r = copy.rectTransform;
                r.anchoredPosition = cam.WorldToScreenPoint(b.center);
                r.sizeDelta = worldSize * pixelsPerUnit;
                r.localRotation = Quaternion.Euler(0f, 0f, t.eulerAngles.z);
                r.localScale = new Vector3((sr.flipX ? -1f : 1f) * Mathf.Sign(scale.x),
                                           (sr.flipY ? -1f : 1f) * Mathf.Sign(scale.y), 1f);
                copy.enabled = true;
            }
        }
        for (int i = used; i < arrowCopies.Count; i++)
            arrowCopies[i].enabled = false;
    }

    private Image ArrowCopy(int index)
    {
        while (arrowCopies.Count <= index)
        {
            GameObject copyObject = new GameObject("arrow");
            copyObject.transform.SetParent(arrowLayer, false);
            RectTransform r = copyObject.AddComponent<RectTransform>();
            r.anchorMin = r.anchorMax = Vector2.zero;
            // Centred, so a flip mirrors it in place
            r.pivot = new Vector2(0.5f, 0.5f);
            Image copy = copyObject.AddComponent<Image>();
            copy.raycastTarget = false;
            // Draw the sprite's own mesh, as the SpriteRenderer does, so an arrow sprite that ever
            // ends up tight-packed in an atlas doesn't drag its neighbours' pixels along
            copy.useSpriteMesh = true;
            arrowCopies.Add(copy);
        }
        return arrowCopies[index];
    }

    private void FindArrows()
    {
        arrows = FindObjectsByType<InteractableObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        arrows = Array.FindAll(arrows, a => a.IsSceneArrow);
    }

    // A rect on this overlay canvas (no scaler, so canvas units are screen pixels) in screen space
    private static Rect ScreenRect(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    private static void Ensure()
    {
        if (instance != null) return;

        GameObject root = new GameObject("Day4CarryStrip");
        DontDestroyOnLoad(root);
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // Above the scene, under Navigation's blackout (10) so it goes dark with the fades
        canvas.sortingOrder = 5;

        GameObject imageObject = new GameObject("carry");
        imageObject.transform.SetParent(root.transform, false);
        RectTransform rect = imageObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = imageObject.AddComponent<Image>();
        image.color = Color.white;
        image.raycastTarget = false;
        image.preserveAspect = true;
        image.enabled = false;

        AspectRatioFitter fitter = imageObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;

        // Copies of the scene arrows the strip covers, just above it (and still under the blackout)
        GameObject arrowObject = new GameObject("arrows");
        arrowObject.transform.SetParent(root.transform, false);
        Canvas arrowCanvas = arrowObject.AddComponent<Canvas>();
        arrowCanvas.overrideSorting = true;
        arrowCanvas.sortingOrder = 6;
        RectTransform arrowRect = arrowObject.GetComponent<RectTransform>();
        arrowRect.anchorMin = Vector2.zero;
        arrowRect.anchorMax = Vector2.one;
        arrowRect.offsetMin = Vector2.zero;
        arrowRect.offsetMax = Vector2.zero;

        // Its own canvas so it can sit above the rest of the UI (still under the dialogue box at 100)
        GameObject blackObject = new GameObject("black");
        blackObject.transform.SetParent(root.transform, false);
        Canvas blackCanvas = blackObject.AddComponent<Canvas>();
        blackCanvas.overrideSorting = true;
        blackCanvas.sortingOrder = 50;
        RectTransform blackRect = blackObject.GetComponent<RectTransform>();
        blackRect.anchorMin = Vector2.zero;
        blackRect.anchorMax = Vector2.one;
        blackRect.offsetMin = Vector2.zero;
        blackRect.offsetMax = Vector2.zero;
        Image black = blackObject.AddComponent<Image>();
        black.color = new Color(0f, 0f, 0f, 0f);
        black.raycastTarget = false;
        black.enabled = false;

        instance = root.AddComponent<Day4CarryStrip>();
        instance.image = image;
        instance.black = black;
        instance.arrowLayer = arrowRect;
    }

    private IEnumerator FadeIn(float duration)
    {
        yield return Fade(image, 0f, 1f, duration);
    }

    private static IEnumerator Fade(Image target, float from, float to, float duration)
    {
        Color c = target.color;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            c.a = Mathf.Lerp(from, to, t / duration);
            target.color = c;
            yield return null;
        }
        c.a = to;
        target.color = c;
    }
}
