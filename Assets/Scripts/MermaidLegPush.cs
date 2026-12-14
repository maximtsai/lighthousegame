using UnityEngine;

// The gloves move the saved leg artwork before the next stitching phase.
public class MermaidLegPush : MermaidTarget
{
    [SerializeField] private SpriteRenderer legs;
    [SerializeField] private Sprite nextLegs;
    private bool pushed;
    public override bool CanApply(MermaidTool tool) => tool == MermaidTool.Gloves && !pushed;
    public override int RemainingSteps(MermaidTool tool) => CanApply(tool) ? 1 : 0;
    public override void Apply(MermaidTool tool)
    {
        if (!CanApply(tool)) return;
        pushed = true;
        legs.sprite = nextLegs;
    }
    protected override void SetHover(bool on) { }
}
