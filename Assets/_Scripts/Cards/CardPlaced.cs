using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class CardPlaced : MonoBehaviour, IPointerDownHandler
{
    public event EventHandler OnCardPlaced;
    public event  EventHandler OnCardDropped;
    private bool isPlaced;

    public bool IsPlaced() => isPlaced;
    public void Place(){
        isPlaced = true;
        OnCardPlaced?.Invoke(this, EventArgs.Empty);
    }
    public void Unplaced() => isPlaced = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsPlaced())
        {
         if (eventData.button == PointerEventData.InputButton.Right)
         {
             RectTransform card = GetComponent<RectTransform>();
             transform.localScale = Vector3.one;
             HandSystem.instance.AddCard(card);
          GetComponent<CardSequencer>().EnableAll();

             card.anchorMin = new Vector2(0.5f, 0.5f);
             card.anchorMax = new Vector2(0.5f, 0.5f);
             card.pivot     = new Vector2(0.5f, 0.5f);
             card.anchoredPosition = Vector2.zero;
         }
        }
    }
}