using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Splines;

public class HandManager : MonoBehaviour
{
   public int maxCardCount;
   public SplineContainer handCurve;
   [SerializeField] HandSystem  handSystem;
[SerializeField]List<GameObject> cards;

   public void RemoveCard(GameObject card)
   {
      cards.Remove(card);
      UpdateCard();
   }

   public void AddCard(GameObject card)
   {
      cards.Add(card);
      UpdateCard();
   }
   public void UpdateCard()
   {
      if(cards.Count ==0)return;
      float cardSpacing = 1f / maxCardCount;
      float firstCardPosition = 0.5f - (cards.Count - 1) * cardSpacing / 2;
      Spline spline = handCurve.Spline;
      for (int i = 0; i < cards.Count; i++)
      {
         float p = firstCardPosition + i * cardSpacing;
         Vector3 splinePosition = spline.EvaluatePosition(p);
         Vector3 forward= spline.EvaluateTangent(p);
         Vector3 up = spline.EvaluateUpVector(p);
         Quaternion rotation = Quaternion.LookRotation(up,Vector3.Cross(up,forward).normalized);
         cards[i].transform.DOMove(splinePosition, 0.25f);
         cards[i].transform.DORotateQuaternion(rotation, 0.25f);
      }
   }
}
