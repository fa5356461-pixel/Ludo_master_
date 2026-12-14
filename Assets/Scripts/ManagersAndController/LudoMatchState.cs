using System;
using System.Collections.Generic;

/// <summary>
/// Deterministic Ludo match model shared by local play and network authority.
/// Progress is -1 in base, 0..50 on the common track and 51..56 in home lane.
/// Player order: Red, Blue, Yellow, Green.
/// </summary>
[Serializable]
public class LudoMatchState
{
    public int CurrentPlayer { get; private set; }
    public int DiceValue { get; private set; }
    public bool HasRolled { get; private set; }
    public bool IsFinished { get; private set; }
    public int Winner { get; private set; }

    private readonly int[,] tokenProgress =
        new int[LudoRulesCore.PlayerCount, LudoRulesCore.TokensPerPlayer];

    public LudoMatchState() { Reset(); }

    public int GetTokenProgress(int player, int token)
    {
        ValidateToken(player, token);
        return tokenProgress[player, token];
    }

    public int[] GetPlayerProgress(int player)
    {
        ValidatePlayer(player);
        int[] result = new int[LudoRulesCore.TokensPerPlayer];
        for (int i = 0; i < result.Length; i++) result[i] = tokenProgress[player, i];
        return result;
    }

    public List<int> GetLegalMoves()
    {
        List<int> result = new List<int>();
        if (!HasRolled || IsFinished) return result;
        for (int token = 0; token < LudoRulesCore.TokensPerPlayer; token++)
            if (LudoRulesCore.CanMove(tokenProgress[CurrentPlayer, token], DiceValue))
                result.Add(token);
        return result;
    }

    public bool HasAnyLegalMove()
    {
        return GetLegalMoves().Count > 0;
    }

    public bool CanCurrentPlayerRoll()
    {
        return !IsFinished && !HasRolled;
    }

    public bool ApplyDiceRoll(int value)
    {
        if (!CanCurrentPlayerRoll() || !LudoRulesCore.IsValidDice(value))
            return false;
        DiceValue = value;
        HasRolled = true;
        return true;
    }

    /// <summary>
    /// Resolves a legal move and returns its complete outcome. A false result
    /// means the token selection was illegal and the match state is unchanged.
    /// </summary>
    public bool TryMoveToken(int tokenIndex, out LudoMoveResult result)
    {
        result = null;
        List<int> legal = GetLegalMoves();
        if (!legal.Contains(tokenIndex)) return false;

        int player = CurrentPlayer;
        int oldProgress = tokenProgress[player, tokenIndex];
        int newProgress = LudoRulesCore.GetNextProgress(oldProgress, DiceValue);
        int rolled = DiceValue;

        tokenProgress[player, tokenIndex] = newProgress;
        List<LudoCapturedToken> captures = ResolveCaptures(player, newProgress);

        bool won = LudoRulesCore.HasWon(GetPlayerProgress(player));
        if (won)
        {
            IsFinished = true;
            Winner = player;
        }

        bool extraTurn = rolled == 6;
        DiceValue = 0;
        HasRolled = false;
        if (!IsFinished && !extraTurn) AdvanceTurn();

        result = new LudoMoveResult(
            player, tokenIndex, oldProgress, newProgress, rolled,
            captures, won, extraTurn, CurrentPlayer);
        return true;
    }

    // Backward-compatible API used by earlier integration work.
    public bool MoveToken(int tokenIndex)
    {
        LudoMoveResult ignored;
        return TryMoveToken(tokenIndex, out ignored) &&
               ignored.CapturedTokens.Count > 0;
    }

    /// <summary>
    /// Skips a roll only when no token can legally move. This must be called
    /// after an accepted roll, never before a dice result exists.
    /// </summary>
    public bool PassTurnIfNoLegalMoves()
    {
        if (!HasRolled || IsFinished || HasAnyLegalMove()) return false;
        DiceValue = 0;
        HasRolled = false;
        AdvanceTurn();
        return true;
    }

    public void PassTurn()
    {
        if (IsFinished || !HasRolled) return;
        DiceValue = 0;
        HasRolled = false;
        AdvanceTurn();
    }

    private List<LudoCapturedToken> ResolveCaptures(int movingPlayer, int movingProgress)
    {
        List<LudoCapturedToken> captured = new List<LudoCapturedToken>();
        if (movingProgress < 0 || movingProgress > 50 ||
            LudoRulesCore.IsSafeProgress(movingPlayer, movingProgress))
            return captured;

        for (int opponent = 0; opponent < LudoRulesCore.PlayerCount; opponent++)
        {
            if (opponent == movingPlayer) continue;
            for (int token = 0; token < LudoRulesCore.TokensPerPlayer; token++)
            {
                int enemyProgress = tokenProgress[opponent, token];
                if (LudoRulesCore.CanCapture(
                    movingPlayer, movingProgress, opponent, enemyProgress))
                {
                    tokenProgress[opponent, token] = LudoRulesCore.BaseProgress;
                    captured.Add(new LudoCapturedToken(opponent, token, enemyProgress));
                }
            }
        }
        return captured;
    }

    private void AdvanceTurn()
    {
        CurrentPlayer = LudoRulesCore.GetNextPlayer(CurrentPlayer);
    }

    private static void ValidatePlayer(int player)
    {
        if (!LudoRulesCore.IsValidPlayer(player))
            throw new ArgumentOutOfRangeException("player");
    }

    private static void ValidateToken(int player, int token)
    {
        ValidatePlayer(player);
        if (token < 0 || token >= LudoRulesCore.TokensPerPlayer)
            throw new ArgumentOutOfRangeException("token");
    }

    public void Reset()
    {
        for (int player = 0; player < LudoRulesCore.PlayerCount; player++)
            for (int token = 0; token < LudoRulesCore.TokensPerPlayer; token++)
                tokenProgress[player, token] = LudoRulesCore.BaseProgress;

        CurrentPlayer = 0;
        DiceValue = 0;
        HasRolled = false;
        IsFinished = false;
        Winner = -1;
    }
}

[Serializable]
public sealed class LudoMoveResult
{
    public readonly int Player;
    public readonly int Token;
    public readonly int PreviousProgress;
    public readonly int NewProgress;
    public readonly int Dice;
    public readonly List<LudoCapturedToken> CapturedTokens;
    public readonly bool PlayerWon;
    public readonly bool KeptTurn;
    public readonly int NextPlayer;

    public LudoMoveResult(int player, int token, int previousProgress,
        int newProgress, int dice, List<LudoCapturedToken> capturedTokens,
        bool playerWon, bool keptTurn, int nextPlayer)
    {
        Player = player;
        Token = token;
        PreviousProgress = previousProgress;
        NewProgress = newProgress;
        Dice = dice;
        CapturedTokens = capturedTokens ?? new List<LudoCapturedToken>();
        PlayerWon = playerWon;
        KeptTurn = keptTurn;
        NextPlayer = nextPlayer;
    }
}

[Serializable]
public sealed class LudoCapturedToken
{
    public readonly int Player;
    public readonly int Token;
    public readonly int PreviousProgress;

    public LudoCapturedToken(int player, int token, int previousProgress)
    {
        Player = player;
        Token = token;
        PreviousProgress = previousProgress;
    }
}
