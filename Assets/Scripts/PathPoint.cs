using System.Collections.Generic;
using UnityEngine;

public class PathPoint : MonoBehaviour
{
    public List<PlayerPiece> playerPiecesList = new List<PlayerPiece>();
    public PathObjectParent pathObjectParent;

    private void Awake()
    {
        if (pathObjectParent == null)
            pathObjectParent = GetComponentInParent<PathObjectParent>();
    }

    public void AddPlayerPiece(PlayerPiece playerPiece_)
    {
        if (playerPiece_ == null)
            return;

        // A token must occupy this point only once in the local occupancy list.
        if (!playerPiecesList.Contains(playerPiece_))
            playerPiecesList.Add(playerPiece_);

        RescaleAndRepositionAllPlayerPieces();
    }

    public void RemovePlayerPiece(PlayerPiece playerPiece_)
    {
        if (playerPiece_ == null)
            return;

        playerPiecesList.Remove(playerPiece_);
        RescaleAndRepositionAllPlayerPieces();
    }

    public void RescaleAndRepositionAllPlayerPieces()
    {
        // Remove stale entries before calculating stack positions.
        playerPiecesList.RemoveAll(piece => piece == null);

        int count = playerPiecesList.Count;
        if (count == 0)
            return;

        if (pathObjectParent == null)
            pathObjectParent = GetComponentInParent<PathObjectParent>();

        if (pathObjectParent == null ||
            pathObjectParent.scales == null ||
            pathObjectParent.PositionsDifference == null ||
            count > pathObjectParent.scales.Length ||
            count > pathObjectParent.PositionsDifference.Length)
        {
            Debug.LogWarning("PathPoint stack layout is not configured for " + count + " tokens.", this);
            return;
        }

        float scale = pathObjectParent.scales[count - 1];
        float spacing = pathObjectParent.PositionsDifference[count - 1];
        int extent = count / 2;
        int index = 0;

        for (int offset = count % 2 == 1 ? -extent : -extent;
             offset < (count % 2 == 1 ? extent + 1 : extent);
             offset++)
        {
            PlayerPiece piece = playerPiecesList[index++];
            piece.transform.localScale = new Vector3(scale, scale, 1f);
            piece.transform.position = new Vector3(
                transform.position.x + offset * spacing,
                transform.position.y,
                1f);
        }

        for (int i = 0; i < playerPiecesList.Count; i++)
        {
            SpriteRenderer renderer = playerPiecesList[i].GetComponentInChildren<SpriteRenderer>();
            if (renderer != null)
                renderer.sortingOrder = i;
        }
    }
}
