using UnityEngine;

public class Card : MonoBehaviour
{
    private CardData cardData;
   public void Setup(CardData cardData)
    {
        this.cardData = cardData;
        GetComponent<CardView>().Setup(cardData);
    }
   
    public CardData GetData()
    {
        return cardData;
    }
}
