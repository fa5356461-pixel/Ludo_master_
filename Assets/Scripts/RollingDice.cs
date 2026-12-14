using System.Collections;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class RollingDice : MonoBehaviour
{
    [SerializeField] private int numberGot = 0;
    [SerializeField] private SpriteRenderer numberSpriteHolder;
    [SerializeField] private Sprite[] numberSprite;
    [SerializeField] private GameObject RollingDiceAnim;
    [SerializeField] private int dice_id;

    private Coroutine rollAnimationCoroutine;

    private void OnMouseDown()
    {
        if (GameManager.gm == null || !PhotonNetwork.InRoom)
            return;

        GameManager.gm.RequestDiceRoll(dice_id);
    }

    public bool MatchesDiceId(int id)
    {
        return dice_id == id;
    }

    public void DisplayNetworkRoll(int rolledValue)
    {
        if (rolledValue < 1 || rolledValue > 6)
            return;

        numberGot = rolledValue;
        if (rollAnimationCoroutine != null)
            StopCoroutine(rollAnimationCoroutine);

        rollAnimationCoroutine = StartCoroutine(AnimateDiceResult());
    }

    private IEnumerator AnimateDiceResult()
    {
        if (numberSpriteHolder != null)
            numberSpriteHolder.gameObject.SetActive(false);
        if (RollingDiceAnim != null)
            RollingDiceAnim.SetActive(true);

        yield return new WaitForSeconds(1f);

        if (numberSpriteHolder != null && numberSprite != null &&
            numberSprite.Length >= 6 && numberSprite[numberGot - 1] != null)
        {
            numberSpriteHolder.sprite = numberSprite[numberGot - 1];
            numberSpriteHolder.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogError("Dice number sprites are not assigned correctly.", this);
        }

        if (RollingDiceAnim != null)
            RollingDiceAnim.SetActive(false);

        if (GameManager.gm != null)
        {
            GameManager.gm.numOfStepsToMove = numberGot;
            GameManager.gm.rolledDice = this;
            GameManager.gm.IsRollable = false;
        }

        rollAnimationCoroutine = null;
    }
}
