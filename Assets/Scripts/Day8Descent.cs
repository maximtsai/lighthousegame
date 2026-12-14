using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Day 8's way down from the light room (see Day8). The stairs get darker and don't end, the
/// loose brick comes round again, the bricks fall out of the walls, the walls are faces, and the
/// dead are in them, missing the things he's been picking up around the island. Then Camborne. He
/// runs until he's outside, and won't go back in.
///
/// The frames are the "Staircase horror sequence" from the art Drive, in Resources/Day8Descent.
/// They're 660x400 like the climb screens, so they go straight onto the climb scene's background.
/// Clicking goes on down; the flashing walls and Camborne play by themselves. The down arrow shows
/// for the first flights, then it's gone.
/// </summary>
public class Day8Descent : MonoBehaviour
{
    private const string FramesPath = "Day8Descent";
    // Under the dialogue box (100), so the lines still show over the black at the end
    private const int SortingOrder = 90;

    // Frame numbers, 1-based as the files are named
    private const int LoopBrickFrame = 9;      // the loose brick, outlined, again
    private const int BricksFallFrom = 10;     // to 18: the walls come apart
    private const int FacesFrom = 19;          // to 27: the walls are faces, flashing
    private const int DeadFrom = 28;           // to 32: a boot, a hand, a lung, an arm, a bare foot
    private const int CamborneFrom = 33;       // to 37: something forms in the wall; Camborne

    private LHClimbScript climb;
    private Sprite[] frames;
    private GameObject downArrow;
    private Image black;
    private bool running;
    private int lastDialogueFrame = -10;

    public static void Play(LHClimbScript climb)
    {
        Day8Descent descent = climb.gameObject.AddComponent<Day8Descent>();
        descent.climb = climb;
        descent.StartCoroutine(descent.Run());
    }

    void Update()
    {
        if (!running) return;

        // The climb scene's own arrows lead nowhere now. Navigation clears this once its fade-in
        // is done, so it's held here rather than set once.
        if (!GameState.Get<bool>("navigationBlocked"))
            GameState.Set("navigationBlocked", true);
        if (DialogueManager.DialogueIsOpen())
            lastDialogueFrame = Time.frameCount;
    }

    private IEnumerator Run()
    {
        running = true;
        GameState.Set("minigame_open", true);
        GameState.Set("navigationBlocked", true);

        frames = LoadFrames();
        climb.HideScreens();
        BuildBlack();

        if (frames.Length < CamborneFrom + 4)
        {
            // No frames to show: straight out, so the day can still go on
            Debug.LogWarning($"Day8Descent: expected 37 frames in Resources/{FramesPath}, found {frames.Length}");
            yield return Say("Back down, then.");
            yield return RunOut();
            yield break;
        }

        // The first flights, as usual. The arrow is there to show the way, for now.
        downArrow = climb.FindScreenObject("down4_DownArrow");
        if (downArrow != null) downArrow.SetActive(true);
        Show(1);
        yield return new WaitForSeconds(1f);
        yield return Say("Back down, then.");

        for (int f = 2; f < LoopBrickFrame; f++)
        {
            yield return Step(f);
            if (f == 5) yield return Say("Darker than it should be.");
        }
        yield return Say("How many flights was that?");

        // The brick he passed on the way down, as if he hadn't. The arrow's gone.
        if (downArrow != null) downArrow.SetActive(false);
        yield return Step(LoopBrickFrame);
        yield return Say("The loose brick.## I already passed it.");

        // The walls come apart
        for (int f = BricksFallFrom; f < FacesFrom; f++)
        {
            yield return WaitClick();
            if (f % 2 == 0) MessageBus.Instance.Publish("PlaySound", "Brick Fall Out");
            else Footsteps();
            Show(f);
            if (f == 13) yield return Say("They're all coming loose.");
        }

        // The walls are faces, flashing
        yield return WaitClick();
        MessageBus.Instance.Publish("PlaySound", "Brick Fall Out");
        for (int f = FacesFrom; f < DeadFrom; f++)
        {
            Show(f);
            yield return new WaitForSeconds(f % 2 == 1 ? 0.14f : 0.09f);
        }
        yield return new WaitForSeconds(0.6f);

        // The dead in them
        for (int f = DeadFrom; f < CamborneFrom; f++)
        {
            yield return Step(f);
            if (f == DeadFrom) yield return Say("A boot.## Just the one.");
            if (f == CamborneFrom - 1) yield return Say("And the bare foot to go with it.");
        }

        // Something forms in the wall
        yield return WaitClick();
        for (int f = CamborneFrom; f < frames.Length; f++)
        {
            Show(f);
            yield return new WaitForSeconds(0.35f);
        }
        Show(frames.Length);
        MessageBus.Instance.Publish("PlaySound", "camborne_jumpscare");
        yield return Shake(climb.Background != null ? climb.Background.transform : null, 0.7f, 0.12f);
        yield return Say("Camborne.");

        yield return RunOut();
    }

    // Down the stairs at a run, in the dark, until he's outside
    private IEnumerator RunOut()
    {
        yield return Fade(black, 0f, 1f, 0.5f);
        for (int i = 0; i < 4; i++)
        {
            Footsteps();
            yield return new WaitForSeconds(0.45f);
        }

        GameState.Set(Day8.FledKey, true);
        running = false;
        GameState.Set("minigame_open", false);
        GameState.Set("navigationBlocked", false);
        Navigation.GoToScene(GameConsts.OUTDOORSSCENE);
    }

    private IEnumerator Step(int frame)
    {
        yield return WaitClick();
        Footsteps();
        Show(frame);
    }

    private static void Footsteps()
    {
        MessageBus.Instance.Publish("PlaySound", "footsteps2");
    }

    private void Show(int frame)
    {
        SpriteRenderer bg = climb.Background;
        int index = Mathf.Clamp(frame, 1, frames.Length) - 1;
        if (bg != null && frames.Length > 0)
            bg.sprite = frames[index];
    }

    // A fresh click, once any dialogue is out of the way (and not the click that closed it)
    private IEnumerator WaitClick()
    {
        while (true)
        {
            yield return null;
            if (DialogueManager.DialogueIsOpen() || Time.frameCount - lastDialogueFrame <= 1)
                continue;
            if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
                yield break;
        }
    }

    private static IEnumerator Say(params string[] lines)
    {
        bool done = false;
        Dialogue dialogue = DialogueManager.ShowDialogueFromText(lines);
        dialogue.onDialogueEnd.AddListener(() => done = true);
        while (!done)
            yield return null;
    }

    // Numbered "stairdown horror sequence1" to "...37", in that order
    private static Sprite[] LoadFrames()
    {
        List<Sprite> list = new List<Sprite>(Resources.LoadAll<Sprite>(FramesPath));
        list.Sort((a, b) => TrailingNumber(a.name).CompareTo(TrailingNumber(b.name)));
        return list.ToArray();
    }

    private static int TrailingNumber(string name)
    {
        int end = name.Length;
        int start = end;
        while (start > 0 && char.IsDigit(name[start - 1]))
            start--;
        return start < end ? int.Parse(name.Substring(start, end - start)) : 0;
    }

    private void BuildBlack()
    {
        GameObject root = new GameObject("Day8DescentBlack");
        root.transform.SetParent(transform, false);
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;

        GameObject imageObject = new GameObject("black");
        imageObject.transform.SetParent(root.transform, false);
        RectTransform rect = imageObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        black = imageObject.AddComponent<Image>();
        black.color = new Color(0f, 0f, 0f, 0f);
        black.raycastTarget = false;
    }

    private static IEnumerator Fade(Image image, float from, float to, float duration)
    {
        Color c = image.color;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            c.a = Mathf.Lerp(from, to, t / duration);
            image.color = c;
            yield return null;
        }
        c.a = to;
        image.color = c;
    }

    private static IEnumerator Shake(Transform target, float duration, float strength)
    {
        if (target == null) yield break;
        Vector3 origin = target.localPosition;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float falloff = 1f - t / duration;
            Vector2 offset = Random.insideUnitCircle * strength * falloff;
            target.localPosition = origin + new Vector3(offset.x, offset.y, 0f);
            yield return null;
        }
        target.localPosition = origin;
    }
}
