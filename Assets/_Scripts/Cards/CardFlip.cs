using System.Collections;
using UnityEngine;

public class CardFlip : MonoBehaviour
{
    public GameObject front;
    public GameObject back;

    bool isFlipping = false;

    public void Flip()
    {
        if (!isFlipping)
            StartCoroutine(FlipAnimation());
    }

    IEnumerator FlipAnimation()
    {
        isFlipping = true;

        for (float i = 0; i <= 90; i += 10)
        {
            transform.rotation = Quaternion.Euler(0, i, 0);
            yield return null;
        }

        back.SetActive(false);
        front.SetActive(true);

        for (float i = 90; i <= 180; i += 10)
        {
            transform.rotation = Quaternion.Euler(0, i, 0);
            yield return null;
        }

        isFlipping = false;
    }
}