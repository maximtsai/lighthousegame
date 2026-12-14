using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

public class BedroomMiscLogic : MonoBehaviour
{
    [SerializeField] private AudioClip bgLoop1;
    [SerializeField] private AudioClip bgLoop2;
    [SerializeField] private AudioClip wakeupSound;

    [Header("Day 4: Mermaid In Camborne's Bed")]
    [SerializeField] private Sprite mermaidOnBedDay;
    [SerializeField] private Sprite mermaidOnBedNight;
    [Tooltip("Shown over her while Camborne's bed is hovered.")]
    [SerializeField] private Sprite mermaidOnBedOutline;
    [SerializeField] private Vector3 mermaidOnBedPosition = new Vector3(-2.8f, -0.1f, -1.1f);

    [Header("Day 5: Dream")]
    [Tooltip("Her as a rotting corpse, for the jumpscare. Placeholder: the Day 7 body. The peaceful half " +
             "of the dream uses Mermaid On Bed Night.")]
    [SerializeField] private Sprite day5DreamCorpse;

    [Header("Day 8: Dream")]
    [Tooltip("Her bed, empty, at night: the dream opens on it.")]
    [SerializeField] private Sprite day8DreamEmptyBed;
    [Tooltip("Optional: her face peeking up from under his bed, red light pouring out of her eyes. " +
             "Without it the scare is a red flash.")]
    [SerializeField] private Sprite day8DreamScare;

    private const string Day6FlashSeenKey = "day6_lighthouse_flash_seen";
    // At or below this the Day 6 flash comes in red. Same cut-off as the mirror's two lowest lines.
    private const int LowSanity = 0;

    void Start()
    {
        gameObject.AddComponent<MermaidOnBed>().Init(mermaidOnBedDay, mermaidOnBedNight, mermaidOnBedOutline, mermaidOnBedPosition);

        if (Ambience.Instance != null) {
            Ambience ambience = Ambience.Instance;
    
            // Update track 1
            UpdateTrack(ambience, bgLoop1, 0.6f, 1);

            bool isThunderstorm = GameState.Get<bool>("thunderstorm", false);
            if (isThunderstorm)
            {
                ambience.CheckAndApplyRainIndoors(GameConsts.BEDROOMSCENE);
            }
            else
            {
                // Update track 2
                UpdateTrack(ambience, bgLoop2, 0.21f, 2);
            }
        }
        Debug.Log("bedroom misc logic");

        BeginDay();

        // Day 8: back from tending her, he remembers the lighthouse
        if (Day8.IsToday && Day5.CareTreated && !GameState.Get<bool>(Day8.LighthouseRecalledKey, false))
            RecallLighthouse();

        // Day 6 night: the lighthouse he's been ignoring flashes through the window
        if (GameState.Get<int>("day") == 6 && GameState.Get<bool>("is_nighttime")
            && !GameState.Get<bool>(Day6FlashSeenKey, false))
        {
            StartCoroutine(Day6LighthouseFlash());
        }

        if (GameState.Get<bool>("hand_cut") && !GameState.Get<bool>("hand_cleaned"))
        {
            if (GameState.Get<int>("day") != 3)
            {
                DialogueManager.ShowDialogueFromText(new string[] { "I should bandage my hand." });
            }
        }
    }

    // Two sweeps of light across the room, like the beam turning past. He takes it for lightning.
    private IEnumerator Day6LighthouseFlash()
    {
        // Hold the room still from the moment he walks in, so he can't get into bed (and into the
        // next day's cutscene) before the flash has played
        GameState.Set(Day6FlashSeenKey, true);
        GameState.Set("navigationBlocked", true);
        yield return new WaitForSeconds(1.2f);
        while (DialogueManager.DialogueIsOpen())
            yield return null;

        GameObject root = new GameObject("Day6LighthouseFlash");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // Under the dialogue box (100)
        canvas.sortingOrder = 50;

        GameObject flashObject = new GameObject("flash");
        flashObject.transform.SetParent(root.transform, false);
        RectTransform rect = flashObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image flash = flashObject.AddComponent<Image>();
        // Low sanity: the light that sweeps the room is red, the lighthouse's own colour. He
        // still calls it lightning.
        bool red = GameState.Get<int>("sanity") <= LowSanity;
        flash.color = red ? new Color(0.85f, 0.08f, 0.05f, 0f) : new Color(1f, 0.97f, 0.85f, 0f);
        flash.raycastTarget = false;

        for (int i = 0; i < 2; i++)
        {
            yield return FadeFlash(flash, 0f, 0.55f, 0.08f);
            yield return FadeFlash(flash, 0.55f, 0f, 0.5f);
            yield return new WaitForSeconds(0.6f);
        }

        Destroy(root);
        GameState.Set("navigationBlocked", false);

        // Storm clouds is what he wrote down this morning, if he got it right, so it must be lightning
        bool calledIt = GameState.Get<bool>("recorded_weather") && GameState.Get<bool>("weather_correct");
        DialogueManager.ShowDialogueFromText(new string[]
        {
            "A flash through the window.##.## ...No thunder.",
            calledIt ? "Cumulonimbus.## Called it.## Just lightning." : "Just lightning."
        });
    }

    private static IEnumerator FadeFlash(Image image, float from, float to, float duration)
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

    private void BeginDay()
    {
        if (GameState.Get<bool>("day_began"))
            return;

        GameState.Set("day_began", true);

        int day = GameState.Get<int>("day");
        Debug.Log("Begin day " + day);

        // Days 5 and 8 wake from their dreams first, so the sound waits until then
        if (day != Day5.Day && day != Day8.Day)
            PlayWakeupSound();
        switch (day)
        {
            case 1:
                MessageBus.Instance.Publish("AddTaskString", "generic/task_wash_up");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_breakfast");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_weather");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_lighthouse");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_fish");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_dinner");
                break;
            case 2:
                MessageBus.Instance.Publish("AddTaskString", "generic/task_breakfast");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_weather");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_work");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_fish");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_dinner");
                MessageBus.Instance.Publish("AddTaskString", "generic/go_to_sleep");
                break;
            case 3:
                MessageBus.Instance.Publish("AddTaskString", "generic/task_wash_hand");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_breakfast");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_weather");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_work");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_find_scissors");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_finish_maintenance");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_fish");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_dinner");
                MessageBus.Instance.Publish("AddTaskString", "generic/go_to_sleep");
                ShowDay3Dialogue();
                break;
            case 4:
                MessageBus.Instance.Publish("AddTaskString", "generic/task_breakfast");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_weather");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_work");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_survey_beach");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_bury_bodies");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_fish");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_dinner");
                MessageBus.Instance.Publish("AddTaskString", "generic/go_to_sleep");
                break;
            case 5:
                // Her first, then the routine. "Do Your Job" is swapped for collecting fish for her
                // once he's outside (OutdoorsMiscLogic).
                MessageBus.Instance.Publish("AddTaskString", "generic/task_tend_her");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_breakfast");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_weather");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_work");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_dinner");
                MessageBus.Instance.Publish("AddTaskString", "generic/go_to_sleep");
                // The dream of her rotting beside him, then waking to find her still there. After a
                // Continue the dream's already been seen, so it's straight to waking.
                System.Action wake = () =>
                {
                    PlayWakeupSound();
                    DialogueManager.ShowDialogueFromText(new string[]
                    {
                        "Just a dream.## She's still there.## Still breathing.",
                        "She's not rotting.## She isn't.",
                        "Something is wriggling out of her legs."
                    });
                };
                if (GameState.Get<bool>(Day5.DreamSeenKey, false))
                    wake();
                else
                    Day5Dream.Play(mermaidOnBedNight, day5DreamCorpse, wake);
                break;
            case 6:
                // Like Day 5, but her flowers come first: picked in the field, then put on her at the
                // end of the treatment to cover the smell. "Do Your Job" is swapped for collecting fish
                // for her once he's outside (OutdoorsMiscLogic), landing after her treatment.
                MessageBus.Instance.Publish("AddTaskString", "generic/task_breakfast");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_weather");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_work");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_flowers");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_tend_her");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_dinner");
                MessageBus.Instance.Publish("AddTaskString", "generic/go_to_sleep");
                DialogueManager.ShowDialogueFromText(new string[]
                {
                    "The smell wakes you.## It's her.",
                    "Flowers might cover it."
                });
                break;
            case 7:
                // Day 6 again, only worse: flowers first, then her treatment (which starts by ripping
                // off yesterday's rotted flowers and ends with fresh ones), then fish for her.
                MessageBus.Instance.Publish("AddTaskString", "generic/task_breakfast");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_weather");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_work");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_flowers");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_tend_her");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_dinner");
                MessageBus.Instance.Publish("AddTaskString", "generic/go_to_sleep");
                // Yesterday's flowers, if he put any on her (FlowerMinigame.KeptKey on Day 6)
                bool flowersYesterday = GameState.Get<int>("flowers_day6_kept", 0) > 0;
                DialogueManager.ShowDialogueFromText(new string[]
                {
                    "Worse than yesterday.",
                    flowersYesterday
                        ? "The flowers have gone brown on her.## Fresh ones, then."
                        : "Should've brought her flowers.## Today, then."
                });
                break;
            case 8:
                // Day 7's list. Once she's tended he remembers the lighthouse, and her fish is crossed
                // out for it (RecallLighthouse).
                MessageBus.Instance.Publish("AddTaskString", "generic/task_breakfast");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_weather");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_work");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_flowers");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_tend_her");
                MessageBus.Instance.Publish("AddTaskString", "generic/task_dinner");
                MessageBus.Instance.Publish("AddTaskString", "generic/go_to_sleep");
                // The dream picks up from Day 5's: her bed empty, something under his
                System.Action wakeDay8 = () =>
                {
                    PlayWakeupSound();
                    DialogueManager.ShowDialogueFromText(new string[]
                    {
                        "Cold sweat.## The sheets are soaked through.",
                        "She's in her bed.## Where else would she be."
                    });
                };
                if (GameState.Get<bool>(Day8.DreamSeenKey, false))
                    wakeDay8();
                else
                    Day5Dream.PlayDay8(day8DreamEmptyBed, day8DreamScare, wakeDay8);
                break;
        }
    }

    // Day 8: "Tend To Her" is done, so the rest of the day would be her fish. Not today.
    private void RecallLighthouse()
    {
        GameState.Set(Day8.LighthouseRecalledKey, true);
        Dialogue recall = DialogueManager.ShowDialogueFromText(new string[]
        {
            "That groaning this morning.",
            "I haven't checked the lighthouse in days.## I'm in big trouble."
        });
        recall.onDialogueEnd.AddListener(() =>
        {
            MessageBus.Instance.Publish("CompleteTask", "task_fish");
            MessageBus.Instance.Publish("AddTaskStringImportant", "generic/task_lighthouse");
        });
    }

    private void ShowDay3Dialogue()
    {
        // Phase 1: Plain dialogue with no choices
        Dialogue dialogue = ScriptableObject.CreateInstance<Dialogue>();
        dialogue.text = new List<string>(new string[] 
        { 
            "You take a look at your hand.", 
            "Feels like bugs are crawling underneath it." 
        });
        dialogue.choices = new List<string>();
        dialogue.consequences = new List<UnityEngine.Events.UnityEvent>();
        dialogue.onDialogueEnd = new UnityEngine.Events.UnityEvent();
        dialogue.onDialogueEndImmediate = new UnityEngine.Events.UnityEvent();

        // When player clicks through the last line, show a second dialogue with choices
        dialogue.onDialogueEnd.AddListener(() =>
        {
            ShowDay3Choices();
        });

        DialogueManager.ShowDialogue(dialogue);
    }

    private void ShowDay3Choices()
    {
        // Phase 2: Same last line, now with choice buttons
        Dialogue choiceDialogue = ScriptableObject.CreateInstance<Dialogue>();
        choiceDialogue.text = new List<string>(new string[] 
        { 
            "Scratch your hand?" 
        });
        choiceDialogue.choices = new List<string>(new string[] { "SCRATCH", "LEAVE IT ALONE" });
        choiceDialogue.consequences = new List<UnityEngine.Events.UnityEvent>();
        choiceDialogue.onDialogueEnd = new UnityEngine.Events.UnityEvent();
        choiceDialogue.onDialogueEndImmediate = new UnityEngine.Events.UnityEvent();

        UnityEngine.Events.UnityEvent scratchEvent = new UnityEngine.Events.UnityEvent();
        scratchEvent.AddListener(() =>
        {
            // This choice only comes up once (Day 3 morning); Day 4's scratching goes through HandScratch.
            handlogic hand = FindFirstObjectByType<handlogic>(FindObjectsInactive.Include);
            if (hand != null)
            {
                hand.Scratch();
            }
            MessageBus.Instance.Publish("CompleteTask", "task_wash_hand");
        });

        UnityEngine.Events.UnityEvent leaveEvent = new UnityEngine.Events.UnityEvent();
        leaveEvent.AddListener(() =>
        {
            DialogueManager.ShowDialogueFromText(new string[] { "You endure the intense itchiness." });
            MessageBus.Instance.Publish("PlusSanity", -1);
            MessageBus.Instance.Publish("CompleteTask", "task_wash_hand");
        });

        choiceDialogue.consequences.Add(scratchEvent);
        choiceDialogue.consequences.Add(leaveEvent);

        DialogueManager.ShowDialogue(choiceDialogue);
    }

    private void UpdateTrack(Ambience ambience, AudioClip newClip, float volume, int channel)
    {
        // Check if the new clip is different from the current clip
        AudioClip currentClip = ambience.GetCurrentClip(channel);
        if (currentClip != newClip)
        {
            // Play new clip if it's different
            ambience.PlayTrack(newClip, volume, channel);
        }
        else
        {
            // Update volume if the clip is the same
            ambience.SetVolume(channel, volume);
        }
    }

    private void PlayWakeupSound()
    {
        if (wakeupSound != null)
        {
            MessageBus.Instance.Publish("PlaySound", wakeupSound);
            return;
        }

        string clip = UnityEngine.Random.value < 0.5f ? "wakeup" : "wakeup2";
        MessageBus.Instance.Publish("PlaySound", clip);
    }
}
