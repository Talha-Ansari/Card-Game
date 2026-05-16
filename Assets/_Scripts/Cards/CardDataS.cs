using UnityEngine;

public enum CardType
{
    Loyalist,
    Champion,
    MythicalBeast,
    GodPower,
    Relic,
    Realm
}

[CreateAssetMenu(menuName = "Cards/Card")]
public class CardDataS : ScriptableObject
{
   public CardData cardData;
}
