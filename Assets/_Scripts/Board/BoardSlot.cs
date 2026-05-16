using TMPro;
using UnityEngine;

public class BoardSlot : MonoBehaviour
{
    [SerializeField] private TMP_Text temp;
    public CardType allowedType;
    [SerializeField] private float cardSize;
    [SerializeField] private RectTransform holderPosition;

    private void Start()
    {
        temp.text = allowedType.ToString();
    }

    public bool CanPlaceCard(CardDrag card)
    {
        // return true;
        var cardTmp = card.GetComponent<Card>();

        return cardTmp.GetData().type == allowedType;
    }

    public void PlaceCard(CardDrag card)
    {
        var rect = card.GetComponent<RectTransform>();

        rect.SetParent(holderPosition);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one * cardSize;
        rect.transform.rotation = Quaternion.identity;
        FindObjectOfType<HandSystem>().RemoveCard(rect);
    }
}