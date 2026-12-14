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
}
