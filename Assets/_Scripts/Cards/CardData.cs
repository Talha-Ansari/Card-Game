
using UnityEngine;

[System.Serializable]
public class CardData
{
    public string cardName;
    public Sprite artwork;

    public CardType type;
    public bool graveyard;
    public int cost;
    public int attack;
    public int defense;
    public int worship;
}
