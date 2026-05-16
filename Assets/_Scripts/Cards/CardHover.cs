using UnityEngine;
using DG.Tweening;
using UnityEngine.EventSystems;

public class CardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,IPointerDownHandler
{
    public bool cardHovered = false;
    RectTransform rect;

    Vector2 hoverStartPos;
    Vector3 startScale;

    Tween moveTween;
    Tween scaleTween;

    int originalSiblingIndex;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        startScale = rect.localScale;
        Invoke(nameof(CanHover),.5f);
    }

    void CanHover()
    {
        cardHovered = true;
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if(!cardHovered)return;
        hoverStartPos = rect.anchoredPosition;

        moveTween?.Kill();
        scaleTween?.Kill();

        // Save original order
        originalSiblingIndex = rect.GetSiblingIndex();

        // Bring to front
        rect.SetAsLastSibling();

        moveTween = rect.DOAnchorPosY(hoverStartPos.y + 80f, 0.2f);
        scaleTween = rect.DOScale(startScale * 1.2f, 0.2f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if(!cardHovered)return;
        moveTween?.Kill();
        scaleTween?.Kill();

        moveTween = rect.DOAnchorPos(hoverStartPos, 0.2f);
        scaleTween = rect.DOScale(startScale, 0.2f);

        // Restore original order
        rect.SetSiblingIndex(originalSiblingIndex);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        moveTween?.Kill();
        scaleTween?.Kill();
    }

    public void Disable()
    {
        cardHovered = false;
    }

    public void Enable()
    {
        cardHovered = true;
    }
}