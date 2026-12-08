using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using Oracle.ManagedDataAccess.Client;
using HuanBank.Api.DAO.Models;
using HuanBank.Api.Exceptions;
using HuanBank.Api.Authorization;
namespace HuanBank.Api.DAO;
using HuanBank.Api.Util;
class AccountDAO : IAccountDAO
{
    private readonly Database _database;

    public AccountDAO(Database database)
    {
        _database = database;
    }

    // Kiem tra ton tai
    public bool Exists(string AccountNumber)
    {
        using OracleConnection conn = _database.GetConnection();
        int dem = conn.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM ACCOUNTS WHERE ACCOUNT_NUMBER=:AccountNumber", new { AccountNumber });
        return dem > 0;
    }

    public LoginAccountRecord? GetLoginAccount(string accountNumber)
    {
        using OracleConnection conn = _database.GetConnection();
        return conn.QuerySingleOrDefault<LoginAccountRecord>(
            "SELECT PASSWORD, STATUS FROM ACCOUNTS WHERE ACCOUNT_NUMBER = :accountNumber",
            new { accountNumber });
    }

    public IReadOnlyList<RoleRecord> GetActiveRoles(string accountNumber)
    {
        using OracleConnection conn = _database.GetConnection();
        return conn.Query<RoleRecord>(
            @"SELECT r.ID AS Id, r.ROLE_NAME AS RoleName, r.DESCRIPTION AS Description
              FROM ACCOUNTS a
              JOIN ACCOUNT_ROLES ar ON ar.ACCOUNT_ID = a.ID
              JOIN ROLES r ON r.ID = ar.ROLE_ID
              WHERE a.ACCOUNT_NUMBER = :accountNumber AND a.STATUS = 'ACTIVE'
              ORDER BY r.ID",
            new { accountNumber }).AsList();
    }

    public IReadOnlyList<RoleRecord> GetRolesWithPermission(string accountNumber, string permissionCode)
    {
        using OracleConnection conn = _database.GetConnection();
        return LoadRolesWithPermission(conn, null, accountNumber, permissionCode);
    }

    private static IReadOnlyList<RoleRecord> LoadRolesWithPermission(
        OracleConnection conn, OracleTransaction? transaction, string accountNumber, string permissionCode) =>
        conn.Query<RoleRecord>(
            @"SELECT r.ID AS Id, r.ROLE_NAME AS RoleName, r.DESCRIPTION AS Description
              FROM ACCOUNTS a
              JOIN ACCOUNT_ROLES ar ON ar.ACCOUNT_ID = a.ID
              JOIN ROLES r ON r.ID = ar.ROLE_ID
              JOIN ROLE_PERMISSIONS rp ON rp.ROLE_ID = r.ID
              WHERE a.ACCOUNT_NUMBER = :accountNumber AND a.STATUS = 'ACTIVE'
                AND rp.PERMISSION_CODE = :permissionCode
              ORDER BY r.ID",
            new { accountNumber, permissionCode }, transaction).AsList();

    public IReadOnlyList<AbacRule> GetAbacRules(long roleId, string actionCode)
    {
        using OracleConnection conn = _database.GetConnection();
        return LoadAbacRules(conn, null, roleId, actionCode);
    }

    private static IReadOnlyList<AbacRule> LoadAbacRules(
        OracleConnection conn, OracleTransaction? transaction, long roleId, string actionCode) =>
        conn.Query<AbacRule>(
            @"SELECT r.RULE_CODE AS RuleCode, RULE_TYPE AS RuleType,
                     NUMERIC_VALUE AS NumericValue, TEXT_VALUE AS TextValue,
                     START_MINUTE AS StartMinute, r.DESCRIPTION AS Description
              FROM ABAC_RULES r JOIN ROLE_ABAC_RULES rr ON rr.RULE_CODE = r.RULE_CODE
              WHERE rr.ROLE_ID = :roleId AND ACTION_CODE = :actionCode AND IS_ACTIVE = 'Y'
              ORDER BY r.RULE_CODE",
            new { roleId, actionCode }, transaction).AsList();

    private sealed class AccountBalanceState
    {
        public string Status { get; set; } = "";
        public decimal Balance { get; set; }
    }

    private sealed class TransferDailyUsage
    {
        public decimal TotalAmount { get; set; }
        public int TransferCount { get; set; }
    }

    private static DateTime GetBusinessTime(OracleConnection conn, OracleTransaction transaction) =>
        conn.ExecuteScalar<DateTime>(
            "SELECT CAST(SYSTIMESTAMP AT TIME ZONE '+07:00' AS DATE) FROM DUAL",
            transaction: transaction);

    private static decimal GetDailyAmount(
        OracleConnection conn, OracleTransaction transaction, string accountNumber,
        string transactionType, DateTime businessTime)
    {
        var dayStart = businessTime.Date;
        return conn.ExecuteScalar<decimal>(
            @"SELECT NVL(SUM(AMOUNT), 0)
              FROM TRANSACTIONS
              WHERE ACCOUNT_NUMBER = :accountNumber
                AND TRANSACTION_TYPE = :transactionType
                AND TRANSACTION_DATE >= :dayStart
                AND TRANSACTION_DATE < :nextDay",
            new { accountNumber, transactionType, dayStart, nextDay = dayStart.AddDays(1) },
            transaction);
    }

    // Tao ti khoan
    public void CreateAccount(CreateAccountData account)
    {
        using OracleConnection conn = _database.GetConnection();
        using OracleTransaction trann = conn.BeginTransaction();
        try
        {
            int customerId = conn.ExecuteScalar<int>("SELECT seq_customers.NEXTVAL FROM dual", transaction: trann);

            conn.Execute(
                 @"INSERT INTO CUSTOMERS (ID, FULL_NAME, PHONE, EMAIL, DATE_OF_BIRTH, ADDRESS)
                  VALUES (:customerId, :name, :phone, :email, TO_DATE(:birth,'dd/MM/YYYY'), :address)",
                new
                {
                    customerId,
                    name = account.Name,
                    phone = account.Phone,
                    email = account.Email,
                    birth = account.DateOfBirth,
                    address = account.Address
                },
                trann);

            conn.Execute(
                 "INSERT INTO ACCOUNTS (ACCOUNT_NUMBER, CUSTOMER_ID, PASSWORD, BALANCE, STATUS) VALUES (:AccountNumber, :customerId, :Password, 0, 'ACTIVE')",
                new { account.AccountNumber, customerId, Password = account.Password }, trann);

            var assignedRoles = conn.Execute(
                @"INSERT INTO ACCOUNT_ROLES (ACCOUNT_ID, ROLE_ID)
                  SELECT a.ID, r.ID FROM ACCOUNTS a CROSS JOIN ROLES r
                  WHERE a.ACCOUNT_NUMBER = :AccountNumber AND r.ROLE_NAME = 'Customer'",
                new { account.AccountNumber }, trann);
            if (assignedRoles != 1)
                throw new InvalidOperationException("Customer role is missing.");

            trann.Commit();
        }
        catch (OracleException ex)
        {
            trann.Rollback();

            if (ex.Message.Contains("UQ_KHACHHANG_SDT", StringComparison.OrdinalIgnoreCase))
            {
                throw new PhoneAlreadyExistsException(ex);
            }

            if (ex.Message.Contains("UQ_KHACHHANG_EMAIL", StringComparison.OrdinalIgnoreCase))
            {
                throw new EmailAlreadyExistsException(ex);
            }

            if (ex.Message.Contains("PK_TAI_KHOAN", StringComparison.OrdinalIgnoreCase))
            {
                throw new AccountAlreadyExistsException(ex);
            }

            throw;
        }
        catch
        {
            trann.Rollback();
            throw;
        }
    }

    // Cong/tru so du, tra ve ca so du truoc va sau (dung RETURNING cho so du sau)
    private (decimal before, decimal after) UpdateBalance(OracleConnection conn, OracleTransaction tran, string AccountNumber, decimal delta)
    {
        decimal before = conn.ExecuteScalar<decimal>(
            "SELECT BALANCE FROM ACCOUNTS WHERE ACCOUNT_NUMBER = :AccountNumber FOR UPDATE", new { AccountNumber }, tran);

        var p = new DynamicParameters();
        p.Add(":delta", delta);
        p.Add(":AccountNumber", AccountNumber);
        p.Add(":soDuMoi", dbType: DbType.Decimal, direction: ParameterDirection.Output);

        conn.Execute(
            "UPDATE ACCOUNTS SET BALANCE = BALANCE + :delta WHERE ACCOUNT_NUMBER = :AccountNumber RETURNING BALANCE INTO :soDuMoi",
            p, tran);

        decimal after = p.Get<decimal>(":soDuMoi");
        return (before, after);
    }

    private static long InsertTransactionRow(OracleConnection conn, OracleTransaction transaction,
        string accountNumber, string? counterpart, string type, decimal amount,
        (decimal before, decimal after) balance, DateTime businessTime, long? transactionId = null)
    {
        var transactionRowId = conn.ExecuteScalar<long>("SELECT seq_transactions.NEXTVAL FROM dual", transaction: transaction);
        var sessionId = transactionId ?? transactionRowId;
        conn.Execute(
            @"INSERT INTO TRANSACTIONS (ID, TRANSACTION_ID, ACCOUNT_NUMBER, COUNTERPART_ACCOUNT_NUMBER,
                                        TRANSACTION_TYPE, AMOUNT, BALANCE_BEFORE, BALANCE_AFTER, TRANSACTION_DATE)
              VALUES (:transactionRowId, :sessionId, :accountNumber, :counterpart, :type, :amount, :before, :after, :businessTime)",
            new { transactionRowId, sessionId, accountNumber, counterpart, type, amount, balance.before, balance.after, businessTime }, transaction);
        return sessionId;
    }

    public BalanceOperationResult TryTransferMoney(string AccountNumber1, string AccountNumber2, decimal a)
    {
        using OracleConnection conn = _database.GetConnection();
        using OracleTransaction trann = conn.BeginTransaction();
        try
        {
            conn.Query<string>(
                @"SELECT ACCOUNT_NUMBER
                  FROM ACCOUNTS
                  WHERE ACCOUNT_NUMBER IN (:AccountNumber1, :AccountNumber2)
                  ORDER BY ACCOUNT_NUMBER
                  FOR UPDATE",
                new { AccountNumber1, AccountNumber2 }, trann).AsList();

            var sender = conn.QuerySingle<AccountBalanceState>(
                "SELECT STATUS AS Status, BALANCE AS Balance FROM ACCOUNTS WHERE ACCOUNT_NUMBER = :AccountNumber",
                new { AccountNumber = AccountNumber1 }, trann);
            if (sender.Balance < a)
            {
                trann.Rollback();
                return BalanceOperationResult.InsufficientBalance;
            }

            // The source row is locked above: two transfers from one account cannot
            // both pass a daily limit using the same prior total.
            var roles = LoadRolesWithPermission(conn, trann, AccountNumber1, BankPermissions.Transfer);
            var businessTime = GetBusinessTime(conn, trann);
            var dayStart = businessTime.Date;
            var usage = conn.QuerySingle<TransferDailyUsage>(
                @"SELECT NVL(SUM(AMOUNT), 0) AS TotalAmount,
                         COUNT(*) AS TransferCount
                  FROM TRANSACTIONS
                  WHERE ACCOUNT_NUMBER = :accountNumber
                    AND TRANSACTION_TYPE = 'TRANSFER_OUT'
                    AND TRANSACTION_DATE >= :dayStart
                    AND TRANSACTION_DATE < :nextDay",
                new { accountNumber = AccountNumber1, dayStart, nextDay = dayStart.AddDays(1) }, trann);
            var denial = sender.Status != "ACTIVE" ? "Tài khoản gửi không hoạt động." :
                AbacEvaluator.GetRoleDenialReason(roles, BankPermissions.Transfer, role =>
                    AbacEvaluator.GetTransferDenialReason(LoadAbacRules(conn, trann, role.Id, AbacActions.Transfer),
                        a, usage.TotalAmount, usage.TransferCount, businessTime));
            if (denial is not null)
            {
                trann.Rollback();
                return BalanceOperationResult.Denied(denial);
            }

            var senderBalance = UpdateBalance(conn, trann, AccountNumber1, -a);
            var recipientBalance = UpdateBalance(conn, trann, AccountNumber2, a);
            var id = InsertTransactionRow(conn, trann, AccountNumber1, AccountNumber2, "TRANSFER_OUT", a, senderBalance, businessTime);
            InsertTransactionRow(conn, trann, AccountNumber2, AccountNumber1, "TRANSFER_IN", a, recipientBalance, businessTime, id);

            trann.Commit();
            return BalanceOperationResult.Success;
        }
        catch
        {
            trann.Rollback();
            throw;
        }
    }

    // Nap tien
    public BalanceOperationResult Deposit(string actorAccountNumber, string AccountNumber, decimal a)
    {
        using OracleConnection conn = _database.GetConnection();
        using OracleTransaction trann = conn.BeginTransaction();
        try
        {
            var account = conn.QuerySingle<AccountBalanceState>(
                @"SELECT STATUS AS Status, BALANCE AS Balance
                  FROM ACCOUNTS WHERE ACCOUNT_NUMBER = :AccountNumber FOR UPDATE",
                new { AccountNumber }, trann);
            var roles = LoadRolesWithPermission(conn, trann, actorAccountNumber, BankPermissions.Deposit);
            var businessTime = GetBusinessTime(conn, trann);
            var amountToday = GetDailyAmount(conn, trann, AccountNumber, "DEPOSIT", businessTime);
            var denial = account.Status != "ACTIVE" ? "Tài khoản nhận tiền không hoạt động." :
                AbacEvaluator.GetRoleDenialReason(roles, BankPermissions.Deposit, role =>
                    AbacEvaluator.GetAccountScopeDenialReason(LoadAbacRules(conn, trann, role.Id, AbacActions.AccountAccess),
                        actorAccountNumber, AccountNumber) ??
                    AbacEvaluator.GetAmountDenialReason(LoadAbacRules(conn, trann, role.Id, AbacActions.Deposit),
                        a, amountToday));
            if (denial is not null)
            {
                trann.Rollback();
                return BalanceOperationResult.Denied(denial);
            }

            var balance = UpdateBalance(conn, trann, AccountNumber, a);
            InsertTransactionRow(conn, trann, AccountNumber, null, "DEPOSIT", a, balance, businessTime);

            trann.Commit();
            return BalanceOperationResult.Success;
        }
        catch
        {
            trann.Rollback();
            throw;
        }
    }

    // Rut tien
    public BalanceOperationResult TryWithdraw(string AccountNumber, decimal a)
    {
        using OracleConnection conn = _database.GetConnection();
        using OracleTransaction trann = conn.BeginTransaction();
        try
        {
            var account = conn.QuerySingle<AccountBalanceState>(
                @"SELECT STATUS AS Status, BALANCE AS Balance
                  FROM ACCOUNTS WHERE ACCOUNT_NUMBER = :AccountNumber FOR UPDATE",
                new { AccountNumber }, trann);
            if (account.Balance < a)
            {
                trann.Rollback();
                return BalanceOperationResult.InsufficientBalance;
            }

            var businessTime = GetBusinessTime(conn, trann);
            var amountToday = GetDailyAmount(conn, trann, AccountNumber, "WITHDRAW", businessTime);
            var roles = LoadRolesWithPermission(conn, trann, AccountNumber, BankPermissions.Withdraw);
            var denial = account.Status != "ACTIVE" ? "Tài khoản rút tiền không hoạt động." :
                AbacEvaluator.GetRoleDenialReason(roles, BankPermissions.Withdraw, role =>
                    AbacEvaluator.GetAmountDenialReason(LoadAbacRules(conn, trann, role.Id, AbacActions.Withdraw),
                        a, amountToday));
            if (denial is not null)
            {
                trann.Rollback();
                return BalanceOperationResult.Denied(denial);
            }

            var balance = UpdateBalance(conn, trann, AccountNumber, -a);
            InsertTransactionRow(conn, trann, AccountNumber, null, "WITHDRAW", a, balance, businessTime);

            trann.Commit();
            return BalanceOperationResult.Success;
        }
        catch
        {
            trann.Rollback();
            throw;
        }
    }

    public decimal GetBalance(string AccountNumber)
    {
        using OracleConnection conn = _database.GetConnection();
        return conn.ExecuteScalar<decimal>(
            "SELECT BALANCE FROM ACCOUNTS WHERE ACCOUNT_NUMBER = :AccountNumber", new { AccountNumber });
    }

    public AccountRecord? GetAccountInfor(string AccountNumber)
    {
        using OracleConnection conn = _database.GetConnection();

        string sql = @"SELECT a.ACCOUNT_NUMBER as AccountNumber, c.FULL_NAME as FullName, c.PHONE, c.EMAIL, c.DATE_OF_BIRTH as DateOfBirth, c.ADDRESS, a.BALANCE
                       FROM ACCOUNTS a
                       JOIN CUSTOMERS c ON a.CUSTOMER_ID = c.ID
                       WHERE a.ACCOUNT_NUMBER = :AccountNumber";

        return conn.QueryFirstOrDefault<AccountRecord>(sql, new { AccountNumber });
    }

    public List<TransactionHistoryRecord> GetTransactionHistory(string AccountNumber)
    {
        using OracleConnection conn = _database.GetConnection();
        const string sql = @"SELECT TRANSACTION_ID AS TransactionId, ACCOUNT_NUMBER AS AccountNumber,
                COUNTERPART_ACCOUNT_NUMBER AS CounterAccount, TRANSACTION_TYPE AS TransactionType,
                AMOUNT, BALANCE_BEFORE AS BalanceBefore, BALANCE_AFTER AS BalanceAfter, TRANSACTION_DATE AS TransactionDate
            FROM TRANSACTIONS
            WHERE ACCOUNT_NUMBER = :AccountNumber
            ORDER BY TRANSACTION_ID ASC";

        return conn.Query<TransactionHistoryRecord>(sql, new { AccountNumber }).ToList();
    }
}
