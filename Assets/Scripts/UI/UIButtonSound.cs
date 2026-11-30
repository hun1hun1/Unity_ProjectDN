using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent, RequireComponent(typeof(Button))]
public sealed class UIButtonSound : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private SfxId hoverSfx;
    [SerializeField] private SfxId clickSfx;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip clickClip;

    private Button button;

    private void Awake() { button = GetComponent<Button>(); }

    private void OnEnable() { button.onClick.AddListener(PlayClick); }
    private void OnDisable() { button.onClick.RemoveListener(PlayClick); }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isActiveAndEnabled && button.isActiveAndEnabled && button.IsInteractable())
            GameSfx.Play(hoverSfx, directClip: hoverClip);
    }

    internal static void PlayFallbackClick(Button target)
    {
        if (target == null || !target.TryGetComponent(out UIButtonSound sound) || !sound.isActiveAndEnabled ||
            (sound.clickSfx == SfxId.None && sound.clickClip == null)) GameSfx.Play(SfxId.GenericUiClick);
    }

    internal static void AddFallbackHover(Button target)
    {
        if (target == null) return;
        if (!target.TryGetComponent(out UIButtonSound sound)) sound = target.gameObject.AddComponent<UIButtonSound>();
        if (sound.hoverSfx == SfxId.None && sound.hoverClip == null) sound.hoverSfx = SfxId.GenericUiHover;
    }

    private void PlayClick()
    {
        GameSfx.Play(clickSfx, directClip: clickClip);
    }
}
