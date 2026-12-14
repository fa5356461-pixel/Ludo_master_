using System;
using System.Collections.Generic;

/// <summary>
/// Shared Ludo rule calculations ported from the user's Flutter Ludo model.
/// Progress: -1 = base, 0..50 = outer track, 51..56 = home lane.
/// Player order: 0 Red, 1 Blue, 2 Yellow, 3 Green.
/// </summary>
public static class LudoRulesCore
{
    public const int BaseProgress = -1;
    public const int FinishProgress = 56;
    public const int PlayerCount = 4;
    public const int TokensPerPlayer = 4;

    private static readonly int[] StartOffsets = { 0, 13, 26, 39 };
    private static readonly HashSet<int> SafeCells =
        new HashSet<int> { 0, 8, 13, 21, 26, 34, 39, 47 };

    public static bool IsValidPlayer(int playerIndex)
    {
        return playerIndex >= 0 && playerIndex < PlayerCount;
    }

    public static bool IsValidDice(int dice)
    {
        return dice >= 1 && dice <= 6;
    }

    public static bool CanEnterFromBase(int dice)
    {
        return dice == 6;
    }

    public static bool CanMove(int progress, int dice)
    {
        if (!IsValidDice(dice))
            return false;

        if (progress == BaseProgress)
            return CanEnterFromBase(dice);

        if (progress < 0 || progress >= FinishProgress)
            return false;

        return progress + dice <= FinishProgress;
    }

    public static int GetNextProgress(int progress, int dice)
    {
        if (!CanMove(progress, dice))
            return progress;

        return progress == BaseProgress ? 0 : progress + dice;
    }

    public static bool HasWon(IList<int> tokenProgress)
    {
        if (tokenProgress == null || tokenProgress.Count != TokensPerPlayer)
            return false;

        for (int i = 0; i < tokenProgress.Count; i++)
        {
            if (tokenProgress[i] != FinishProgress)
                return false;
        }

        return true;
    }

    public static int GetGlobalCell(int playerIndex, int progress)
    {
        if (!IsValidPlayer(playerIndex) || progress < 0 || progress > 50)
            return -1;

        return (StartOffsets[playerIndex] + progress) % 52;
    }

    public static bool IsSafeProgress(int playerIndex, int progress)
    {
        int globalCell = GetGlobalCell(playerIndex, progress);
        return globalCell >= 0 && SafeCells.Contains(globalCell);
    }

    public static bool CanCapture(int movingPlayer, int movingProgress,
        int opponentPlayer, int opponentProgress)
    {
        if (!IsValidPlayer(movingPlayer) || !IsValidPlayer(opponentPlayer) ||
            movingPlayer == opponentPlayer ||
            movingProgress < 0 || movingProgress > 50 ||
            opponentProgress < 0 || opponentProgress > 50)
            return false;

        int movingCell = GetGlobalCell(movingPlayer, movingProgress);
        int opponentCell = GetGlobalCell(opponentPlayer, opponentProgress);

        if (SafeCells.Contains(movingCell))
            return false;

        return movingCell == opponentCell;
    }

    public static bool ShouldKeepTurn(int dice, bool captured, bool reachedFinish)
    {
        // Flutter game rules grant an extra turn only for rolling a six.
        return dice == 6;
    }

    public static int GetNextPlayer(int currentPlayer)
    {
        if (!IsValidPlayer(currentPlayer))
            return 0;

        return (currentPlayer + 1) % PlayerCount;
    }

    /// <summary>
    /// Three consecutive sixes cancel the current roll and pass the turn.
    /// Call once for each completed dice roll.
    /// </summary>
    public static bool ShouldSkipAfterThreeSixes(int dice, ref int consecutiveSixes)
    {
        if (!IsValidDice(dice))
            return false;

        if (dice == 6)
        {
            consecutiveSixes++;
            if (consecutiveSixes >= 3)
            {
                consecutiveSixes = 0;
                return true;
            }
        }
        else
        {
            consecutiveSixes = 0;
        }

        return false;
    }
}