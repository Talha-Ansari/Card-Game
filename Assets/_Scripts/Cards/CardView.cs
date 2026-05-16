using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CardView : MonoBehaviour
{
    public Image artwork;
    public TMP_Text nameText;
public TMP_Text cardTypeText;
 
    [SerializeField] private CardFlip _cardFlip;
    public void Setup(CardData dataS)
    {
        artwork.sprite = dataS.artwork;
        nameText.text = dataS.cardName;
        cardTypeText.text=dataS.type.ToString();
        _cardFlip.Flip();
    }

   
}