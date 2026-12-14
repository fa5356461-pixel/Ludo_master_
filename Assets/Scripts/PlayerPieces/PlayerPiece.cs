using System.Collections;
using UnityEngine;
using Photon.Pun;

public class PlayerPiece : MonoBehaviour
{
    public bool canMove;
    public bool moveNow;
    public int numberOfStepsAlreadyMoved;
    public PathObjectParent pathsParent;
    public PathPoint previousPathPoint;
    public PathPoint CurrentPathPoint;
    public PhotonView PV;
    public Vector3 a;
    public bool isReady;

    private Coroutine moveStepsCoroutine;

    private void Awake()
    {
        if (pathsParent == null) pathsParent = FindObjectOfType<PathObjectParent>();
        if (PV == null) PV = GetComponent<PhotonView>();
    }

    [PunRPC]
    public void MoveSteps(PathPoint[] pathPointsToMoveOn)
    {
        if (pathPointsToMoveOn == null || pathPointsToMoveOn.Length == 0)
        {
            Debug.LogWarning("MoveSteps ignored: path is missing.");
            return;
        }
        if (moveStepsCoroutine != null) StopCoroutine(moveStepsCoroutine);
        moveStepsCoroutine = StartCoroutine(MoveStepsEnum(pathPointsToMoveOn));
    }

    public void MakePlayerReadyToMove(PathPoint[] pathPointsToMoveOn)
    {
        if (pathPointsToMoveOn == null || pathPointsToMoveOn.Length == 0 || pathPointsToMoveOn[0] == null)
        {
            Debug.LogWarning("Cannot place token: start path point is missing.");
            return;
        }
        isReady = true;
        transform.position = pathPointsToMoveOn[0].transform.position;
        numberOfStepsAlreadyMoved = 1;
        previousPathPoint = CurrentPathPoint = pathPointsToMoveOn[0];
        CurrentPathPoint.AddPlayerPiece(this);
        if (GameManager.gm != null) GameManager.gm.AddPathPoint(CurrentPathPoint);
    }

    private IEnumerator MoveStepsEnum(PathPoint[] pathPointsToMoveOn)
    {
        yield return new WaitForSeconds(0.25f);
        int steps = GameManager.gm != null ? GameManager.gm.numOfStepsToMove : 0;

        int targetIndex = numberOfStepsAlreadyMoved + steps - 1;

        if (!canMove || !isReady || previousPathPoint == null || CurrentPathPoint == null ||
            steps <= 0 || numberOfStepsAlreadyMoved < 0 ||
            targetIndex < numberOfStepsAlreadyMoved || targetIndex >= pathPointsToMoveOn.Length)
        {
            canMove = false;
            moveStepsCoroutine = null;
            yield break;
        }

        // Validate the complete route before moving. This prevents a missing
        // scene reference from leaving a token visually between path points.
        for (int i = numberOfStepsAlreadyMoved; i <= targetIndex; i++)
        {
            if (pathPointsToMoveOn[i] == null)
            {
                Debug.LogWarning("Token move cancelled: a path point is not assigned.", this);
                canMove = false;
                moveStepsCoroutine = null;
                yield break;
            }
        }

        PathPoint oldPoint = CurrentPathPoint;
        oldPoint.RescaleAndRepositionAllPlayerPieces();

        for (int i = numberOfStepsAlreadyMoved; i <= targetIndex; i++)
        {
            transform.position = pathPointsToMoveOn[i].transform.position;
            a = transform.position;
            yield return new WaitForSeconds(0.25f);
        }

        oldPoint.RemovePlayerPiece(this);
        if (GameManager.gm != null)
            GameManager.gm.RemovePathPoint(oldPoint);

        CurrentPathPoint = pathPointsToMoveOn[targetIndex];
        previousPathPoint = CurrentPathPoint;
        CurrentPathPoint.AddPlayerPiece(this);
        if (GameManager.gm != null)
            GameManager.gm.AddPathPoint(CurrentPathPoint);

        numberOfStepsAlreadyMoved = targetIndex + 1;
        canMove = false;
        CompleteNetworkTurn(steps);
        moveStepsCoroutine = null;
    }

    private void CompleteNetworkTurn(int diceValue)
    {
        if (GameManager.gm == null || PV == null || !PhotonNetwork.InRoom)
            return;

        int currentSeat = RoomController.player_id;
        if (currentSeat < 1 || currentSeat > 4)
            return;

        int nextSeat = diceValue == 6 ? currentSeat : (currentSeat % 4) + 1;
        PV.RPC("RPC_CompleteTurn", RpcTarget.All, nextSeat);
    }

    [PunRPC]
    public void RPC_CompleteTurn(int nextSeat)
    {
        if (GameManager.gm == null || nextSeat < 1 || nextSeat > 4)
            return;

        GameManager.gm.turn = nextSeat;
        GameManager.gm.numOfStepsToMove = 0;
        GameManager.gm.rolledDice = null;
        GameManager.gm.IsRollable = true;
        GameManager.gm.RefreshTurnIndicators();
    }

    public void MoveStepMethod(PathPoint[] pathPointsToMoveOn)
    {
        if (PV == null) PV = GetComponent<PhotonView>();
        if (PV == null || !PhotonNetwork.InRoom)
        {
            Debug.LogWarning("Token move requires an active Photon room and PhotonView.");
            return;
        }
        PV.RPC("MoveSteps", RpcTarget.All, pathPointsToMoveOn);
    }
}