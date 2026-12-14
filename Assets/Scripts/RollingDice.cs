using System.Collections;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class RollingDice : MonoBehaviour
{
    private PhotonView PV;

    [SerializeField] private int numberGot = 0;
    [SerializeField] private SpriteRenderer numberSpriteHolder;
    [SerializeField] private Sprite[] numberSprite;
    [SerializeField] private GameObject RollingDiceAnim;
    [SerializeField] private int dice_id;

    private Coroutine rollAnimationCoroutine;
    private bool canDiceRoll = true;

    private void Start()
    {
        PV = GetComponent<PhotonView>();
        if (PV == null)
            Debug.LogError("RollingDice requires a PhotonView component.", this);
    }

    private void Update()
    {
        // The legacy piece scripts set IsRollable when a turn completes.
        // Re-enable this seat's dice only when it becomes that seat's turn.
        if (canDiceRoll == false && GameManager.gm != null &&
            GameManager.gm.IsRollable && GameManager.gm.turn == dice_id)
        {
            canDiceRoll = true;
        }
    }

    private void OnMouseDown()
    {
        if (PV == null || !PhotonNetwork.InRoom || GameManager.gm == null)
            return;

        if (RoomController.player_id != dice_id ||
            RoomController.player_id != GameManager.gm.turn ||
            !GameManager.gm.IsRollable || !canDiceRoll)
            return;

        // The Master Client validates the turn and generates the shared result.
        PV.RPC("RPC_RequestRoll", RpcTarget.MasterClient);
    }

    [PunRPC]
    private void RPC_RequestRoll(PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient || !PhotonNetwork.InRoom ||
            GameManager.gm == null || PhotonNetwork.CurrentRoom == null)
            return;

        Player sender = info.Sender;
        if (sender == null || !canDiceRoll || !GameManager.gm.IsRollable)
            return;

        int senderSeat = GetSeatForActor(sender.ActorNumber);
        if (senderSeat != dice_id || senderSeat != GameManager.gm.turn)
            return;

        // Lock immediately on the Master Client to reject duplicate requests.
        canDiceRoll = false;
        GameManager.gm.IsRollable = false;

        int rolledValue = Random.Range(1, 7);
        PV.RPC("RPC_ReceiveRoll", RpcTarget.All, rolledValue);
    }

    private int GetSeatForActor(int actorNumber)
    {
        Player[] players = PhotonNetwork.PlayerList;
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i].ActorNumber == actorNumber)
                return i + 1;
        }
        return -1;
    }

    [PunRPC]
    public void RPC_ReceiveRoll(int rolledValue, PhotonMessageInfo info)
    {
        if (info.Sender == null || !info.Sender.IsMasterClient)
        {
            Debug.LogWarning("Ignored dice result not sent by the Master Client.");
            return;
        }

        if (rolledValue < 1 || rolledValue > 6)
        {
            Debug.LogWarning("Ignored invalid dice result: " + rolledValue);
            return;
        }

        canDiceRoll = false;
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
            Debug.LogError("Dice number sprites are not assigned correctly.");
        }

        if (RollingDiceAnim != null)
            RollingDiceAnim.SetActive(false);

        if (GameManager.gm != null)
        {
            GameManager.gm.numOfStepsToMove = numberGot;
            GameManager.gm.rolledDice = this;
            GameManager.gm.IsRollable = false;
        }

        // Allow another roll only after the current turn has been completed.
        rollAnimationCoroutine = null;
    }

    public void AllowNextRoll()
    {
        canDiceRoll = true;
    }
}