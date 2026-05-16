using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class HandSystem : MonoBehaviour
{
    public static HandSystem instance;
    public RectTransform handArea;

    public float cardSpacing = 180f;
    public float curveHeight = 80f;
    public float angleStep = 8f;

    public float animationTime = 0.25f;

    private List<RectTransform> cards = new List<RectTransform>();

    private void Awake()
    {
        instance = this;
    }

    private void Update()
    {

        if (Input.GetKeyDown(KeyCode.D) && cards.Count > 0)
            RemoveCard(cards[0]);
    }

    public void AddCard(RectTransform card)
    {
        cards.Add(card);

        card.SetParent(handArea);

        UpdateHand();
    }

    public void RemoveCard(RectTransform card)
    {
        cards.Remove(card);
        // Destroy(card.gameObject);
        UpdateHand();
    }

    public void UpdateHand()
    {
        int count = cards.Count;

        if (count == 0) return;

        float totalWidth = (count - 1) * cardSpacing;
        float startX = -totalWidth / 2f;

        for (int i = 0; i < count; i++)
        {
            RectTransform card = cards[i];

            float x = startX + i * cardSpacing;

            float normalized = (i - (count - 1) / 2f);
            float y = -Mathf.Pow(normalized, 2) * curveHeight * 0.1f;

            float angle = -normalized * angleStep;

            card.DOAnchorPos(new Vector2(x, y), animationTime);
            card.DORotate(new Vector3(0, 0, angle), animationTime);
        }
    }
}