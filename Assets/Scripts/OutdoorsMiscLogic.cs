using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class OutdoorsMiscLogic : MonoBehaviour
{
    [SerializeField] private AudioClip bgLoop1;
    [SerializeField] private AudioClip bgLoop2;
    // [SerializeField] CutsceneManager CsManager;
    [SerializeField] private MiscObjectClick miscObjectClick;

    [Header("Thunderstorm")]
    [SerializeField] private AudioClip rainLoop;

    [Header("Weather UI (Optional)")]
    [SerializeField] private Button weatherActionButton;

    [Header("Lighthouse Light")]
    [SerializeField] private SpriteRenderer background;
    // The light, separate from the day background and lined up 1:1 with its frames. Only on once
    // the lighthouse has been fixed. The night background still has the light painted in.
    [SerializeField] private Sprite[] lighthouseLightSprites;
    [SerializeField] private float lighthouseLightFrameRate = 4f;

    [Header("Day 3 Lighthouse Flicker")]
    // Night background with the lights out, lined up 1:1 with the night background frames. Only
    // needed at night: by day the separate light is just switched off instead.
    [SerializeField] private Sprite blackoutSprite;

    [Header("Day 6 to 8 Flower Field")]
    // Click area over the meadow that leads into the flower minigame, in world units. It sits
    // behind the scene's own clickables (z -1) and the treasure, so it only catches open grass.
    [SerializeField] private Vector2 day5FieldCenter = new Vector2(-0.6f, -1.0f);
    [SerializeField] private Vector2 day5FieldSize = new Vector2(6f, 1.3f);
    // Twinkles over the meadow until her flowers are picked, so it's clear where to go. Same art
    // as the treasure sparkles.
    [SerializeField] private Sprite sparkleSprite;
    [SerializeField] private RuntimeAnimatorController sparkleController;
    [Tooltip("Where the sparkles sit, relative to the field's centre, in world units.")]
    [SerializeField] private Vector2[] fieldSparkleOffsets =
    {
        new Vector2(-2f, 0.15f), new Vector2(0.3f, -0.25f), new Vector2(2.2f, 0.1f)
    };

    private SpriteRenderer lighthouseLight;

    private const string Day3FlickerSeenKey = "day3_flicker_seen";
    private const string Day6LitSeenKey = "day6_lit_seen";

    void Start()
    {
        UpdateAmbience();

        Dialogue nearlyDark = null;
        if (GameState.Get<bool>("near_nighttime"))
        {
            GameState.Set("near_nighttime", false);
            if (!GameState.Get<bool>("is_nighttime"))
            {
                GameState.Set("is_nighttime", true);
                nearlyDark = Instantiate(miscObjectClick.getDialogue("nearly_dark"));
                DialogueManager.ShowDialogue(nearlyDark);
            }
        }

        bool lit = GameState.Get<bool>("lighthouse_fixed", false);
        if (lit && !GameState.Get<bool>("is_nighttime"))
            CreateLighthouseLight();

        // Day 3: the lighthouse hasn't been right since the scissors broke.
        if (GameState.Get<int>("day") == 3 && lit && lighthouseLight != null)
        {
            StartCoroutine(FlickerRoutine(off => lighthouseLight.enabled = !off));
        }
        else if (GameState.Get<int>("day") == 3 && GameState.Get<bool>("is_nighttime"))
        {
            StartLighthouseFlicker();
            if (!GameState.Get<bool>(Day3FlickerSeenKey, false))
            {
                if (nearlyDark != null)
                    nearlyDark.onDialogueEnd.AddListener(ShowFlickerDialogue);
                else
                    ShowFlickerDialogue();
            }
        }

        // Night on the days nobody tends the lighthouse. Day 5: it's dark, as it should be.
        // Day 6: it's lit anyway, and he takes it for lightning (as he does the flash in the bedroom).
        if (GameState.Get<bool>("is_nighttime") && !lit)
        {
            if (Day5.IsToday)
            {
                SpriteRenderer blackout = CreateBlackout("day5_blackout");
                if (blackout != null) blackout.enabled = true;
            }
            else if (GameState.Get<int>("day") == 6 && !GameState.Get<bool>(Day6LitSeenKey, false))
            {
                if (nearlyDark != null)
                    nearlyDark.onDialogueEnd.AddListener(ShowDay6LitDialogue);
                else
                    ShowDay6LitDialogue();
            }
        }

        // Days 5 to 8: put off the lighthouse. Days 6 to 8 also have her flowers to pick.
        if (Day5.IsCareDay)
        {
            if (Day5.IsFlowerDay)
                SpawnFlowerField();
            if (!GameState.Get<bool>(Day5.WorkReplacedKey, false))
                ReplaceWorkWithFish(nearlyDark);
        }

        if (Day8.IsToday)
        {
            // Back from the field with her flowers: the lighthouse groans, the way it never has
            if (!Day8.Fled && Day5.FlowersPicked && !GameState.Get<bool>(Day8.CreakHeardKey, false))
                StartCoroutine(Day8CreakRoutine());
            // Out of the lighthouse at a run
            if (Day8.Fled && !GameState.Get<bool>(Day8.FledLineShownKey, false))
                StartCoroutine(Day8FledRoutine());
        }

        // Initialize Weather Button
        // if (weatherActionButton != null)
        // {
        //     weatherActionButton.onClick.AddListener(OnWeatherButtonClicked);
        // }
    }



    // On Day 8 the traps are just for dinner. There's no skin fish to set aside.
    // Day 5 says why; Days 6 and 7 swap the task quietly, and Day 8 sets up the creak.
    private void ReplaceWorkWithFish(Dialogue showAfter)
    {
        GameState.Set(Day5.WorkReplacedKey, true);
        MessageBus.Instance.Publish("CompleteTask", "task_work");
        string task = Day8.IsToday ? "generic/task_fish" : "generic/task_fish_her";
        MessageBus.Instance.Publish("AddTaskBefore", task, "task_dinner");

        string[] lines = Day8.IsToday ? new string[] { "The lighthouse can wait.## Again." }
            : Day5.IsToday ? new string[] { "No lighthouse today.", "Fish for her instead." }
            : null;
        if (lines == null) return;
        System.Action line = () => DialogueManager.ShowDialogueFromText(lines);
        if (showAfter != null)
            showAfter.onDialogueEnd.AddListener(() => line());
        else
            line();
    }

    private void SpawnFlowerField()
    {
        GameObject field = new GameObject("flower_field");
        field.transform.position = new Vector3(day5FieldCenter.x, day5FieldCenter.y, -0.1f);
        BoxCollider2D box = field.AddComponent<BoxCollider2D>();
        box.size = day5FieldSize;
        field.AddComponent<ClickTarget>().onClick = ClickFlowerField;

        if (!Day5.FlowersPicked)
            AddFieldSparkles(field.transform);
    }

    private void AddFieldSparkles(Transform field)
    {
        if (sparkleSprite == null || fieldSparkleOffsets == null) return;

        foreach (Vector2 offset in fieldSparkleOffsets)
        {
            GameObject sparkle = new GameObject("field_sparkle");
            sparkle.transform.SetParent(field, false);
            sparkle.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
            SpriteRenderer sr = sparkle.AddComponent<SpriteRenderer>();
            sr.sprite = sparkleSprite;
            // Same as the treasure sparkles
            sr.sortingOrder = 6;
            if (sparkleController != null)
            {
                Animator animator = sparkle.AddComponent<Animator>();
                animator.runtimeAnimatorController = sparkleController;
                // Out of step with each other, so they don't all twinkle at once
                animator.Play(0, -1, Random.value);
            }
        }
    }

    // Day 8: once whatever's on screen has been said, a long creak and break from the lighthouse
    private IEnumerator Day8CreakRoutine()
    {
        // The incoming fade clears navigationBlocked. Hold world input independently until
        // the dialogue takes over, so the player can't walk away before the sound plays.
        GameState.Set("minigame_open", true);
        yield return new WaitForSeconds(0.6f);
        while (DialogueManager.DialogueIsOpen())
            yield return null;
        yield return new WaitForSeconds(0.4f);

        MessageBus.Instance.Publish("PlaySound", "door_creak_long");
        yield return new WaitForSeconds(0.5f);
        MessageBus.Instance.Publish("PlaySound", "wood_creak");
        yield return new WaitForSeconds(1.2f);
        GameState.Set(Day8.CreakHeardKey, true);
        DialogueManager.ShowDialogueFromText(new string[] { "That came from the lighthouse." });
        GameState.Set("minigame_open", false);
    }

    // Day 8: he's run out of the lighthouse. Put the dinner fish back on the list.
    private IEnumerator Day8FledRoutine()
    {
        GameState.Set("minigame_open", true);
        yield return new WaitForSeconds(0.5f);
        while (DialogueManager.DialogueIsOpen())
            yield return null;

        Dialogue fled = DialogueManager.ShowDialogueFromText(new string[]
        {
            Day8.NotGoingBackLine,
            "I just need to take care of her."
        });
        GameState.Set("minigame_open", false);
        fled.onDialogueEnd.AddListener(() =>
        {
            GameState.Set(Day8.FledLineShownKey, true);
            MessageBus.Instance.Publish("AddTaskBefore", "generic/task_fish", "task_dinner");
        });
    }

    private void ClickFlowerField()
    {
        // Days 6 to 8: picked before her treatment, which ends with putting them on her
        if (Day5.FlowersPicked)
            DialogueManager.ShowDialogueFromText(new string[] { "That's enough flowers for today." });
        else
            Navigation.GoToScene(GameConsts.FLOWERSCENE);
    }

    private void ShowDay6LitDialogue()
    {
        GameState.Set(Day6LitSeenKey, true);
        DialogueManager.ShowDialogueFromText(new string[] { "Flashes over the water.## Lightning, probably." });
    }

    private void ShowFlickerDialogue()
    {
        GameState.Set(Day3FlickerSeenKey, true);
        DialogueManager.ShowDialogueFromText(new string[]
        {
            "The lighthouse is flickering.",
            "Eh.## Good enough."
        });
    }

    private void CreateLighthouseLight()
    {
        if (background == null || lighthouseLightSprites == null || lighthouseLightSprites.Length == 0)
        {
            Debug.LogWarning("OutdoorsMiscLogic: background or lighthouseLightSprites not assigned");
            return;
        }

        // Child of the background so it pans and scales with it, just in front of it like the blackout.
        GameObject lightObject = new GameObject("lighthouse_light");
        lightObject.transform.SetParent(background.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 0f, -0.05f);
        lighthouseLight = lightObject.AddComponent<SpriteRenderer>();
        lighthouseLight.sprite = lighthouseLightSprites[0];
        lighthouseLight.sharedMaterial = background.sharedMaterial;
        lighthouseLight.sortingLayerID = background.sortingLayerID;
        lighthouseLight.sortingOrder = background.sortingOrder;

        if (lighthouseLightSprites.Length > 1)
            StartCoroutine(AnimateLighthouseLight());
    }

    private IEnumerator AnimateLighthouseLight()
    {
        float frameTime = 1f / Mathf.Max(1f, lighthouseLightFrameRate);
        int frame = 0;
        while (lighthouseLight != null)
        {
            yield return new WaitForSeconds(frameTime);
            frame = (frame + 1) % lighthouseLightSprites.Length;
            lighthouseLight.sprite = lighthouseLightSprites[frame];
        }
    }

    private void StartLighthouseFlicker()
    {
        SpriteRenderer blackout = CreateBlackout("day3_blackout");
        if (blackout != null)
            StartCoroutine(FlickerRoutine(off => blackout.enabled = off));
    }

    // The night background with the lighthouse's lights out, laid over the normal one and
    // switched off to start with. Null if the art isn't assigned.
    private SpriteRenderer CreateBlackout(string name)
    {
        if (background == null || blackoutSprite == null)
        {
            Debug.LogWarning("OutdoorsMiscLogic: background or blackoutSprite not assigned for the lights-out night");
            return null;
        }

        // Child of the background so it pans and scales with it. Same sorting order, just in
        // front of it, so the rain and everything else in front of the background stays in front.
        GameObject blackoutObject = new GameObject(name);
        blackoutObject.transform.SetParent(background.transform, false);
        blackoutObject.transform.localPosition = new Vector3(0f, 0f, -0.05f);
        SpriteRenderer blackout = blackoutObject.AddComponent<SpriteRenderer>();
        blackout.sprite = blackoutSprite;
        blackout.sharedMaterial = background.sharedMaterial;
        blackout.sortingLayerID = background.sortingLayerID;
        blackout.sortingOrder = background.sortingOrder;
        blackout.enabled = false;
        return blackout;
    }

    // setLightOff(true) puts the light out: hides the separate light by day, shows the blackout at night.
    private IEnumerator FlickerRoutine(System.Action<bool> setLightOff)
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(1.5f, 3f));

            // Stutter off, back on for a moment, then out for a bit longer.
            setLightOff(true);
            yield return new WaitForSeconds(0.08f);
            setLightOff(false);
            yield return new WaitForSeconds(0.06f);
            setLightOff(true);
            yield return new WaitForSeconds(Random.Range(0.4f, 0.9f));
            setLightOff(false);
        }
    }

    public void UpdateAmbience()
    {
        Ambience ambience = Ambience.Instance;
        bool raining = GameState.Get<bool>("thunderstorm", false);

        // Update track 1
        UpdateTrack(ambience, bgLoop1, 0.9f, 1);
        // Update track 2
        UpdateTrack(ambience, raining && rainLoop != null ? rainLoop : bgLoop2, 0.35f, 2);
    }

    private void UpdateTrack(Ambience ambience, AudioClip newClip, float volume, int channel)
    {
        // Check if the new clip is different from the current clip
        if (ambience == null)
        {
            return;
        }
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
}
