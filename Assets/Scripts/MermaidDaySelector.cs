using UnityEngine;

// Selects the saved treatment hierarchy for the current day, including the Test Day tool.
//
// The Day 5 objects are saved switched off, so nothing from the wrong day ever starts up.
public class MermaidDaySelector : MonoBehaviour
{
    [Tooltip("Shown before the day below.")]
    [SerializeField] private GameObject[] day4Objects;
    [Tooltip("Shown from day5From until day6From.")]
    [SerializeField] private GameObject[] day5Objects;
    [SerializeField] private int day5From = 5;
    [SerializeField] private GameObject[] day6Objects;
    [SerializeField] private int day6From = 6;
    [SerializeField] private GameObject[] day7Objects;
    [SerializeField] private int day7From = 7;
    [SerializeField] private GameObject[] day8Objects;
    [SerializeField] private int day8From = 8;
    [SerializeField] private Sprite day8Body;
    [SerializeField] private GameObject[] day9Objects;
    [SerializeField] private int day9From = 9;
    [SerializeField] private Sprite day9Body;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Sprite day6Body;
    [SerializeField] private Sprite day7Body;

    void Awake()
    {
        int day = GameState.Get<int>("day", 1);
        bool dayNine = day >= day9From && day9Objects != null && day9Objects.Length > 0;
        bool dayEight = !dayNine && day >= day8From && day8Objects != null && day8Objects.Length > 0;
        bool daySeven = !dayNine && !dayEight && day >= day7From && day7Objects != null && day7Objects.Length > 0;
        bool daySix = !dayNine && !dayEight && !daySeven && day >= day6From && day6Objects != null && day6Objects.Length > 0;
        bool dayFive = day >= day5From && !daySix && !daySeven && !dayEight && !dayNine;

        foreach (GameObject go in day4Objects)
        {
            if (go != null) go.SetActive(!dayFive && !daySix && !daySeven && !dayEight && !dayNine);
        }
        foreach (GameObject go in day5Objects)
        {
            if (go != null) go.SetActive(dayFive);
        }
        if (day6Objects != null)
            foreach (GameObject go in day6Objects)
                if (go != null) go.SetActive(daySix);
        if (daySix && body != null && day6Body != null) body.sprite = day6Body;
        if (day7Objects != null)
            foreach (GameObject go in day7Objects)
                if (go != null) go.SetActive(daySeven);
        if (daySeven && body != null && day7Body != null) body.sprite = day7Body;
        if (day8Objects != null)
            foreach (GameObject go in day8Objects)
                if (go != null) go.SetActive(dayEight);
        if (dayEight && body != null && day8Body != null) body.sprite = day8Body;
        if (day9Objects != null)
            foreach (GameObject go in day9Objects)
                if (go != null) go.SetActive(dayNine);
        if (dayNine && body != null && day9Body != null) body.sprite = day9Body;
    }
}
