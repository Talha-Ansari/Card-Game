using System.Collections.Generic;
using UnityEngine;

public class DeckSystem : MonoBehaviour
{
    public RectTransform deckTransform;
    [Header("All possible cards")]
    public List<CardDataS> cardDatabase = new List<CardDataS>();

    [Header("Current deck")]
    public List<CardDataS> deck = new List<CardDataS>();

    /// <summary>
    /// Creates a deck with random cards from the database
    /// </summary>
    public void GenerateRandomDeck(int deckSize)
    {
        deck.Clear();

        if (cardDatabase.Count == 0)
        {
            Debug.LogError("Card Database is empty!");
            return;
        }

        for (int i = 0; i < deckSize; i++)
        {
            CardDataS randomCard = cardDatabase[Random.Range(0, cardDatabase.Count)];
            deck.Add(randomCard);
        }

        ShuffleDeck();
    }

    /// <summary>
    /// Draws the top card from the deck
    /// </summary>
    public RectTransform DrawCard()
    {
        if (deck.Count == 0)
        {
            Debug.Log("Deck Empty");
            return null;
        }
        CardDataS card = deck[0];
        deck.RemoveAt(0);
        if (card == null)
        {
            Debug.Log("No Card Found");
            return null;
        }
        return CardSpawner.Instance.Spawn(card,deckTransform.position);
    }

    /// <summary>
    /// Fisher-Yates shuffle
    /// </summary>
    public void ShuffleDeck()
    {
        for (int i = 0; i < deck.Count; i++)
        {
            int rand = Random.Range(i, deck.Count);

            CardDataS temp = deck[i];
            deck[i] = deck[rand];
            deck[rand] = temp;
        }
    }
}