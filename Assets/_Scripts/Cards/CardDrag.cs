using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class CardDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private Canvas canvas;
    private bool cardDraged;

    private RectTransform rect;
    private Transform startParent;

    private Vector2 startPosition;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();

        Invoke(nameof(Enable), .5f);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!CanDrag()) return;

        startPosition = rect.anchoredPosition;
        startParent = rect.parent;
        GetComponent<CardSequencer>()._cardHover.Disable();
        rect.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!CanDrag()) return;

        rect.anchoredPosition += eventData.delta / canvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!CanDrag()) return;

        // Perform UI raycast
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        BoardSlot slot = null;

        foreach (var result in results)
        {
            slot = result.gameObject.GetComponent<BoardSlot>();
            if (slot != null)
                break;
        }

        if (slot != null && slot.CanPlaceCard(this))
        {
            slot.PlaceCard(this);
            OnCardPlaced?.Invoke(this, EventArgs.Empty);
            Disable();
        }
        else
        {
            // return to hand
            rect.SetParent(startParent);
            rect.anchoredPosition = startPosition;
            GetComponent<CardSequencer>()._cardHover.Enable();


            FindObjectOfType<HandSystem>().UpdateHand();
        }
    }

    public event EventHandler OnCardPlaced;

    public bool CanDrag()
    {
        return cardDraged && GameInputBlocker.CanControlCards();
    }

    public void Disable()
    {
        cardDraged = false;
    }

    public void Enable()
    {
        cardDraged = true;
    }
}