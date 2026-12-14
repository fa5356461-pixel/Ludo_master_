using System.Collections;
using UnityEngine;
using Photon.Pun;

public class RollingDice : MonoBehaviour
{
    private PhotonView PV;

    [SerializeField] private int numberGot = 0;
    [SerializeField] private SpriteRenderer numberSpriteHolder;
    [SerializeField] private Sprite[] numberSprite;
    [SerializeField] private GameObject RollingDiceAnim;
    [SerializeField] private int dice_id;

    private Coroutine generateRandomNumberOnDice_Coroutine;
    private bool canDiceRoll = true;

    private void Start()
    {
        PV = GetComponent<PhotonView>();
    }

    private void OnMouseDown()
    {
        if (PV == null || !PhotonNetwork.InRoom)
            return;

        if (RoomController.player_id != dice_id ||
            RoomController.player_id != GameManager.gm.turn ||
            !GameManager.gm.IsRollable ||
            !canDiceRoll)
        {
            return;
        }

        // Generate one result on the active player's client and send that
        // same result to everyone. Do not buffer dice rolls for future joiners.
        int rolledValue = Random.Range(1, 7);
        GameManager.gm.IsRollable = false;
        PV.RPC("RPC_ReceiveRoll", RpcTarget.All, rolledValue);
    }

    [PunRPC]
    public void RPC_ReceiveRoll(int rolledValue)
    {
        if (rolledValue < 1 || rolledValue > 6)
        {
            Debug.LogWarning("Ignored invalid dice result: " + rolledValue);
            return;
        }

        numberGot = rolledValue;
        if (generateRandomNumberOnDice_Coroutine != null)
            StopCoroutine(generateRandomNumberOnDice_Coroutine);

        generateRandomNumberOnDice_Coroutine =
            StartCoroutine(GenerateRandomNumberOnDice_Enum());
    }

    private IEnumerator GenerateRandomNumberOnDice_Enum()
    {
        if (!canDiceRoll)
            yield break;

        canDiceRoll = false;
        if (numberSpriteHolder != null)
            numberSpriteHolder.gameObject.SetActive(false);

        if (RollingDiceAnim != null)
            RollingDiceAnim.SetActive(true);

        yield return new WaitForSeconds(1f);

        if (numberSpriteHolder != null && numberSprite != null &&
            numberSprite.Length >= 6)
        {
            numberSpriteHolder.sprite = numberSprite[numberGot - 1];
            numberSpriteHolder.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogError("Dice number sprites are not assigned correctly.");
        }

        if (RollingDiceAnim != null)
            RollingDiceAnim.SetActive(false);

        GameManager.gm.numOfStepsToMove = numberGot;
        GameManager.gm.rolledDice = this;
        GameManager.gm.IsRollable = false;

        canDiceRoll = true;
        generateRandomNumberOnDice_Coroutine = null;
    }
}