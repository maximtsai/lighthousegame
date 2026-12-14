using UnityEngine;

// The saved blood layer becomes visible once its nearby worm has been removed.
public class MermaidWormSplatter : MermaidRemovable
{
    [SerializeField] private MermaidWorm sourceWorm;
    private bool revealed;
    void Awake() { if (spriteRenderer != null) spriteRenderer.enabled = false; }
    void Update()
    {
        if (revealed || sourceWorm == null || sourceWorm.RemainingSteps(MermaidTool.Gloves) > 0 || sourceWorm.IsBusy) return;
        revealed = true;
        if (spriteRenderer != null) spriteRenderer.enabled = true;
    }
    public override bool CanApply(MermaidTool tool) => revealed && base.CanApply(tool);
    private static readonly int EdgeStrength = Shader.PropertyToID("_EdgeStrength");
    private MaterialPropertyBlock properties;

    protected override void SetHover(bool on)
    {
        SetEdge(on && CanApply(MermaidTool.Alcohol) ? 0.35f : 0f);
    }

    public override void Apply(MermaidTool tool)
    {
        SetEdge(0f);
        base.Apply(tool);
    }

    private void SetEdge(float strength)
    {
        properties ??= new MaterialPropertyBlock();
        spriteRenderer.GetPropertyBlock(properties);
        properties.SetFloat(EdgeStrength, strength);
        spriteRenderer.SetPropertyBlock(properties);
    }
}
