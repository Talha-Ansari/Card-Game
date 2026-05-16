using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

public class HandArea : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float duration = 0.25f;
    [SerializeField] private float moveUpOffset = 150f;

    private RectTransform rect;
    private Vector2 startPos;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        startPos = rect.anchoredPosition;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        rect.DOKill();
        rect.DOAnchorPosY(startPos.y + moveUpOffset, duration).SetEase(Ease.OutQuad);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        rect.DOKill();
        rect.DOAnchorPosY(startPos.y, duration).SetEase(Ease.OutQuad);
    }

    private void OnDestroy()
    {
        rect.DOKill();
    }
}