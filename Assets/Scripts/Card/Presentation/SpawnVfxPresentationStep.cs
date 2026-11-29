using System.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "Card/Presentation/Steps/Spawn VFX")]
public sealed class SpawnVfxPresentationStep : CardPresentationStep
{
    public GameObject prefab;
    public Vector2 offset;
    [Min(0)] public float duration;
    public bool fitToActorFrame;
    public Rect normalizedFrame;
    public bool behindActor;
    public override void Validate()
    {
        CheckDuration(duration); CheckFinite(offset.x); CheckFinite(offset.y);
        if (!fitToActorFrame) return;
        CheckFinite(normalizedFrame.x); CheckFinite(normalizedFrame.y);
        CheckDuration(normalizedFrame.width); CheckDuration(normalizedFrame.height);
    }
    public override IEnumerator Play(CardPresentationContext context)
    {
        RectTransform visual = context.Visual(target);
        if (visual == null || prefab == null) yield break;
        GameObject item = context.Spawn(prefab, behindActor ? visual.parent : visual);
        if (fitToActorFrame && item.transform is RectTransform rect)
        {
            Rect actor = visual.rect;
            Vector2 point = normalizedFrame.position + Vector2.Scale(normalizedFrame.size, rect.pivot);
            rect.sizeDelta = Vector2.Scale(actor.size, normalizedFrame.size);
            rect.position = visual.TransformPoint(new Vector2(
                actor.xMin + actor.width * point.x, actor.yMin + actor.height * point.y));
            if (behindActor) rect.SetSiblingIndex(visual.GetSiblingIndex());
        }
        else item.transform.localPosition = new Vector3(offset.x, offset.y, 0);
        if (fitToActorFrame && item.TryGetComponent(out UISpriteAnimator animator))
            animator.Play(animator.Animation, false);
        if (duration > 0) { yield return context.Wait(duration); context.Release(item); }
    }
}
