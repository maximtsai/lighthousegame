using UnityEngine;

// The blanket is a separate saved layer so it can leave as the wedding dress goes on.
public class MermaidDress : MermaidBandage
{
    [SerializeField] private SpriteRenderer blanket;

    public override void Apply(MermaidTool tool)
    {
        if (blanket != null) blanket.enabled = false;
        base.Apply(tool);
    }
}
