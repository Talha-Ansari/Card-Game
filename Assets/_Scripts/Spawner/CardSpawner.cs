using System;
using UnityEngine;

public class CardSpawner : MonoBehaviour
{
    public static CardSpawner Instance { get; private set; }
    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private Canvas canvas;

    private void Awake()
    {
        Instance = this;
    }

    public RectTransform Spawn(CardDataS data, Vector3 startPos)
    {
        GameObject card = Instantiate(cardPrefab, canvas.transform);

        RectTransform rect = card.GetComponent<RectTransform>();

        card.GetComponent<Card>().Setup(data.cardData);

        CardSequencer seq = card.GetComponent<CardSequencer>();
        if (seq != null)
            seq.DisableAll(.5f);

        rect.position = startPos;

        return rect;
    }
}