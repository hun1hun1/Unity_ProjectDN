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

    private void PlayClick()
    {
        GameSfx.Play(clickSfx, directClip: clickClip);
    }
}
