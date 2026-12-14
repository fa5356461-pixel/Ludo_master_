using System;
using System.Collections.Generic;

/// <summary>
/// Platform-neutral match state ported from the Flutter LudoGame model.
/// This class contains rules/state only. Scene objects and Photon transport
/// are intentionally kept separate so the existing Unity scene references
/// are not disturbed during the first integration pass.
/// </summary>
[Serializable]
public class LudoMatchState
{
    public int CurrentPlayer { get; private set; }
    public int DiceValue { get; private set; }
    public bool HasRolled { get; private set; }
    public bool IsFinished { get; private set; }
    public bool LastRollSkipped { get; private set; }
    public int ConsecutiveSixes { get; private set; }
    public int Winner { get; private set; }

    private readonly int[,] tokenProgress =
        new int[LudoRulesCore.PlayerCount, LudoRulesCore.TokensPerPlayer];

    public LudoMatchState()
    {
        Reset();
    }

    public int GetTokenProgress(int player, int token)
    {
        ValidateToken(player, token);
        return tokenProgress[player, token];
    }

    public int[] GetPlayerProgress(int player)
    {
        if (!LudoRulesCore.IsValidPlayer(player))
            throw new ArgumentOutOfRangeException("player");

        int[] result = new int[LudoRulesCore.TokensPerPlayer];
        for (int i = 0; i < result.Length; i++)
            result[i] = tokenProgress[player, i];

        return result;
    }

    public List<int> GetLegalMoves()
    {
        List<int> result = new List<int>();
        if (!HasRolled || IsFinished || !LudoRulesCore.IsValidDice(DiceValue))
            return result;

        for (int token = 0; token < LudoRulesCore.TokensPerPlayer; token++)
        {
            if (LudoRulesCore.CanMove(tokenProgress[CurrentPlayer, token], DiceValue))
                result.Add(token);
        }

        return result;
    }

    /// <summary>
    /// Apply a dice value received from the match authority/network.
    /// This method does not generate random values itself.
    /// Returns true if the roll was skipped due to three consecutive sixes.
    /// </summary>
    public bool ApplyDiceRoll(int value)
    {
        if (IsFinished || HasRolled || !LudoRulesCore.IsValidDice(value))
            return false;

        LastRollSkipped = false;

        if (LudoRulesCore.ShouldSkipAfterThreeSixes(value, ref ConsecutiveSixes))
        {
            LastRollSkipped = true;
            DiceValue = 0;
            HasRolled = false;
            AdvanceTurn();
            return true;
        }

        if (value != 6)
            ConsecutiveSixes = 0;
        else
            ConsecutiveSixes++;

        DiceValue = value;
        HasRolled = true;
        return false;
    }

    /// <summary>
    /// Moves a legal token, resolves safe-cell capture and win state.
    /// Returns true when at least one opponent token was captured.
    /// </summary>
    public bool MoveToken(int tokenIndex)
    {
        List<int> legal = GetLegalMoves();
        if (!legal.Contains(tokenIndex))
            return false;

        int player = CurrentPlayer;
        int oldProgress = tokenProgress[player, tokenIndex];
        int newProgress = LudoRulesCore.GetNextProgress(oldProgress, DiceValue);
        tokenProgress[player, tokenIndex] = newProgress;

        bool captured = ResolveCaptures(player, newProgress);

        bool reachedFinish = newProgress == LudoRulesCore.FinishProgress;
        if (LudoRulesCore.HasWon(GetPlayerProgress(player)))
        {
            IsFinished = true;
            Winner = player;
        }

        bool keepTurn = LudoRulesCore.ShouldKeepTurn(DiceValue, captured, reachedFinish);
        DiceValue = 0;
        HasRolled = false;

        if (!IsFinished && !keepTurn)
        {
            ConsecutiveSixes = 0;
            AdvanceTurn();
        }

        return captured;
    }

    public void PassTurn()
    {
        if (IsFinished)
            return;

        DiceValue = 0;
        HasRolled = false;
        ConsecutiveSixes = 0;
        AdvanceTurn();
    }

    private bool ResolveCaptures(int movingPlayer, int movingProgress)
    {
        if (movingProgress < 0 || movingProgress > 50 ||
            LudoRulesCore.IsSafeProgress(movingPlayer, movingProgress))
            return false;

        bool captured = false;

        for (int opponent = 0; opponent < LudoRulesCore.PlayerCount; opponent++)
        {
            if (opponent == movingPlayer)
                continue;

            for (int token = 0; token < LudoRulesCore.TokensPerPlayer; token++)
            {
                int enemyProgress = tokenProgress[opponent, token];
                if (LudoRulesCore.CanCapture(
                    movingPlayer, movingProgress, opponent, enemyProgress))
                {
                    tokenProgress[opponent, token] = LudoRulesCore.BaseProgress;
                    captured = true;
                }
            }
        }

        return captured;
    }

    private void AdvanceTurn()
    {
        CurrentPlayer = LudoRulesCore.GetNextPlayer(CurrentPlayer);
    }

    private static void ValidateToken(int player, int token)
    {
        if (!LudoRulesCore.IsValidPlayer(player))
            throw new ArgumentOutOfRangeException("player");
        if (token < 0 || token >= LudoRulesCore.TokensPerPlayer)
            throw new ArgumentOutOfRangeException("token");
    }

    public void Reset()
    {
        for (int player = 0; player < LudoRulesCore.PlayerCount; player++)
        {
            for (int token = 0; token < LudoRulesCore.TokensPerPlayer; token++)
                tokenProgress[player, token] = LudoRulesCore.BaseProgress;
        }

        CurrentPlayer = 0;
        DiceValue = 0;
        HasRolled = false;
        IsFinished = false;
        LastRollSkipped = false;
        ConsecutiveSixes = 0;
        Winner = -1;
    }
}