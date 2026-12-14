using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class LHFloorScript : MonoBehaviour
{

    [SerializeField] private AudioClip bgLoop1;
    [SerializeField] private AudioClip bgLoop2;
    [SerializeField] private AudioClip finishLoop;
    [SerializeField] private MiscObjectClick miscObjectClick;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Ambience ambience = Ambience.Instance;

        // Update track 1
        UpdateTrack(ambience, bgLoop1, 0.5f, 1);
        // Update track 2
        // Keep the storm's indoor rain on channel 2 instead of the usual loop
        if (GameState.Get<bool>("thunderstorm", false) && ambience != null)
            ambience.CheckAndApplyRainIndoors();
        else
            UpdateTrack(ambience, bgLoop2, 0.23f, 2);
        if (GameState.Get<bool>("lighthouse_fixed"))
        {
            StartCoroutine(PlaySoundDelayedRoutine(finishLoop, 0.2f, true, 0.01f));
        }

        // Day 8: back in after three days away, and it's not how he left it
        if (Day8.IsToday && !GameState.Get<bool>("lighthouse_fixed")
            && !GameState.Get<bool>(Day8.FloorSeenKey, false))
        {
            GameState.Set(Day8.FloorSeenKey, true);
            DialogueManager.ShowDialogueFromText(new string[]
            {
                "Colder in here than outside.",
                "The stairs go up further than they used to."
            });
        }

        // Day 3: if the scissors went missing, show search dialogue. They're really stuck in the wall
        // on the way back up (see LighthouseScissors), so this search never finds them.
        if (GameState.Get<int>("day") == 3 && GameState.Get<bool>("scissorsDrop", false))
        {
            if (!GameState.Get<bool>("ScissorsDisappeared", false))
            {
                Dialogue dialogue = ScriptableObject.CreateInstance<Dialogue>();
                dialogue.text = new List<string>(new string[] 
                { 
                    "You look around the bottom of the stairs for the scissors.", 
                    "It's dim and you grope around in the dark.",
                    "Nothing.## But you heard them fall..." 
                });
                dialogue.choices = new List<string>();
                dialogue.consequences = new List<UnityEngine.Events.UnityEvent>();
                dialogue.onDialogueEnd = new UnityEngine.Events.UnityEvent();
                dialogue.onDialogueEndImmediate = new UnityEngine.Events.UnityEvent();
                dialogue.onDialogueEnd.AddListener(() =>
                {
                    GameState.Set("ScissorsDisappeared", true);
                });
                DialogueManager.ShowDialogue(dialogue);
            }
            else
            {
                DialogueManager.ShowDialogueFromText(new string[] { "Nope, the scissors definitely aren't down here." });
            }
        }
    }
    
    private IEnumerator PlaySoundDelayedRoutine(AudioClip sfx, float volume, bool loop, float delay)
    {
        yield return new WaitForSeconds(delay);
        miscObjectClick.PlaySound(sfx, volume, loop);
    }

    private void UpdateTrack(Ambience ambience, AudioClip newClip, float volume, int channel)
    {
        // Null when Play Mode is entered straight from this scene instead of MainScene.
        if (ambience == null)
            return;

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
    
    
}
