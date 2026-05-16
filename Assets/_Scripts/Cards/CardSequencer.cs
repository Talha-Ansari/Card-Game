using System;
using UnityEngine;

public class CardSequencer : MonoBehaviour
{
   public CardPlaced cardPlaced{ get; private set; }
    public CardHover _cardHover { get; private set; }
    public CardDrag  _cardDrag{ get; private set; }

   private void Awake()
   {
      _cardDrag=GetComponent(typeof(CardDrag)) as CardDrag;
      _cardHover=GetComponent(typeof(CardHover)) as CardHover;
      cardPlaced=GetComponent<CardPlaced>();
   }

   private void Start()
   {
      _cardDrag.OnCardPlaced += CardPlaced;
   }


   private void OnDestroy()
   {
      _cardDrag.OnCardPlaced -= CardPlaced;
      }
   private void CardPlaced(object sender, EventArgs e)
   {
      _cardHover.Disable();
      cardPlaced.Place();
   }


   public void DisableAll(float duration=.25f)
   {
    Disable();
      Invoke(nameof(EnableAll), duration);
   }
   void Disable()
   {
      Debug.Log("Disable");
      _cardDrag.Disable();
      _cardHover.Disable();
   }

    void Enable()
   {
      Debug.Log("Enable");
      _cardDrag.Enable();
      _cardHover.Enable();
      
   }
   public void EnableAll(float duration=.25f)
   {
      Enable();
      Invoke(nameof(DisableAll), duration);
   }

  
}
