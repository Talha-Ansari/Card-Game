using UnityEngine;

public class GameManager : MonoBehaviour
{
    public DeckSystem deck;
    public HandSystem hand;
    public int noOfCardToSpawnInDeck;
    void Start()
    {
        // DrawStartingHand();
        deck.GenerateRandomDeck(noOfCardToSpawnInDeck);
    }

    void DrawStartingHand()
    {
        for (int i = 0; i < 7; i++)
        {
     
            hand.AddCard(deck.DrawCard());
            // hand.AddCard();
            
        }
    }

    public void DrawSingleCard()
    {
        RectTransform card=deck.DrawCard();
        if(card!=null)
            // hand.AddCard(card);
            hand.AddCard(card);
    }
}