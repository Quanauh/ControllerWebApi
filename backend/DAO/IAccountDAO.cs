using HuanBank.Api.DAO.Models;
using HuanBank.Api.Authorization;
namespace HuanBank.Api.DAO;

public interface IAccountDAO
{
    public abstract bool Exists(string AccountNumber);
    LoginAccountRecord? GetLoginAccount(string accountNumber);
    IReadOnlyList<RoleRecord> GetActiveRoles(string accountNumber);
    IReadOnlyList<RoleRecord> GetRolesWithPermission(string accountNumber, string permissionCode);
    IReadOnlyList<AbacRule> GetAbacRules(long roleId, string actionCode);
    void CreateAccount(CreateAccountData account);
    BalanceOperationResult Deposit(string actorAccountNumber, string accountNumber, decimal a);
    BalanceOperationResult TryWithdraw(string AccountNumber, decimal a);
    BalanceOperationResult TryTransferMoney(string AccountNumber1, string AccountNumber2, decimal a);
    decimal GetBalance(string AccountNumber);
    AccountRecord? GetAccountInfor(string AccountNumber);
    List<TransactionHistoryRecord> GetTransactionHistory(string AccountNumber);
}
