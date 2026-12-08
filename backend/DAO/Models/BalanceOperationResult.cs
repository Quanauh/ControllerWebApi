namespace HuanBank.Api.DAO.Models;

public sealed class BalanceOperationResult
{
    public static readonly BalanceOperationResult Success = new();
    public static readonly BalanceOperationResult InsufficientBalance = new();
    public string? DenialReason { get; }

    private BalanceOperationResult(string? denialReason = null) => DenialReason = denialReason;

    public static BalanceOperationResult Denied(string reason) => new(reason);
}
