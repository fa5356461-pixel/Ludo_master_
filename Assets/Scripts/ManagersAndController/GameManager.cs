using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager gm;

    public List<GameObject> turnIndicator = new List<GameObject>();
    public List<GameObject> MyPlayerIndicator = new List<GameObject>();
    public List<GameObject> names = new List<GameObject>();

    public int numOfStepsToMove;
    public RollingDice rolledDice;
    public int MyPlayerNum;
    public int turn = 1;
    public bool IsRollable = true;

    private PhotonView PV;
    private readonly List<PathPoint> playerOnPathPointsList = new List<PathPoint>();

    private void Awake()
    {
        gm = this;
    }

    private void Start()
    {
        PV = GetComponent<PhotonView>();
        RefreshTurnIndicators();

        if (PV == null)
        {
            Debug.LogError("GameManager requires a PhotonView component.");
            return;
        }

        if (PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer != null)
        {
            MyPlayerNum = RoomController.player_id;
            PV.RPC("RPC_SetName", RpcTarget.AllBuffered,
                RoomController.player_id, PhotonNetwork.NickName);
        }
    }

    public void RefreshTurnIndicators()
    {
        for (int i = 0; i < 4; i++)
        {
            if (i < turnIndicator.Count && turnIndicator[i] != null)
                turnIndicator[i].SetActive(i + 1 == turn);

            if (i < MyPlayerIndicator.Count && MyPlayerIndicator[i] != null)
                MyPlayerIndicator[i].SetActive(i + 1 == RoomController.player_id);
        }
    }

    public void AddPathPoint(PathPoint pathPoint)
    {
        if (pathPoint != null && !playerOnPathPointsList.Contains(pathPoint))
            playerOnPathPointsList.Add(pathPoint);
    }

    public void RemovePathPoint(PathPoint pathPoint)
    {
        if (pathPoint != null)
            playerOnPathPointsList.Remove(pathPoint);
    }

    [PunRPC]
    public void RPC_SetName(int playerId, string playerName)
    {
        if (playerId < 1 || playerId > names.Count)
        {
            Debug.LogWarning("Ignored player name for invalid seat: " + playerId);
            return;
        }

        GameObject nameObject = names[playerId - 1];
        if (nameObject == null)
        {
            Debug.LogWarning("Name label is not assigned for seat " + playerId);
            return;
        }

        TMP_Text label = nameObject.GetComponent<TMP_Text>();
        if (label == null)
        {
            Debug.LogWarning("TMP_Text is missing for seat " + playerId);
            return;
        }

        label.text = string.IsNullOrWhiteSpace(playerName) ? "Player " + playerId : playerName;
    }

    private bool diceRollInProgress;

    private void Update()
    {
        // A completed token action sets IsRollable back to true.
        // This unlocks the next authoritative dice request.
        if (IsRollable)
            diceRollInProgress = false;
    }

    public void RequestDiceRoll(int diceId)
    {
        if (PV == null || !PhotonNetwork.InRoom ||
            diceId < 1 || diceId > 4 ||
            RoomController.player_id != diceId ||
            turn != diceId || !IsRollable || diceRollInProgress)
            return;

        PV.RPC("RPC_RequestDiceRoll", RpcTarget.MasterClient, diceId);
    }

    [PunRPC]
    private void RPC_RequestDiceRoll(int diceId, PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient || !PhotonNetwork.InRoom ||
            PhotonNetwork.CurrentRoom == null || diceRollInProgress ||
            !IsRollable || diceId != turn)
            return;

        Player sender = info.Sender;
        if (sender == null || GetSeatForActor(sender.ActorNumber) != diceId)
            return;

        diceRollInProgress = true;
        IsRollable = false;

        int result = Random.Range(1, 7);
        PV.RPC("RPC_ReceiveDiceRoll", RpcTarget.All, diceId, result);
    }

    private int GetSeatForActor(int actorNumber)
    {
        Player[] players = PhotonNetwork.PlayerList;
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] != null && players[i].ActorNumber == actorNumber)
                return i + 1;
        }
        return -1;
    }

    [PunRPC]
    private void RPC_ReceiveDiceRoll(int diceId, int result, PhotonMessageInfo info)
    {
        if (info.Sender == null || !info.Sender.IsMasterClient ||
            diceId < 1 || diceId > 4 || result < 1 || result > 6)
            return;

        RollingDice[] diceObjects = FindObjectsOfType<RollingDice>();
        for (int i = 0; i < diceObjects.Length; i++)
        {
            if (diceObjects[i] != null && diceObjects[i].MatchesDiceId(diceId))
            {
                diceObjects[i].DisplayNetworkRoll(result);
                return;
            }
        }

        Debug.LogError("Could not find the dice object for seat " + diceId);
    }

}
