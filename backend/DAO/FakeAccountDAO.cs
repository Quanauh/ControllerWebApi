using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using HuanBank.Api.DAO.Models;
using HuanBank.Api.Authorization;
using HuanBank.Api.Util;
namespace HuanBank.Api.DAO;

class FakeAccountDAO : IAccountDAO

{
    private readonly Database _database;

    public FakeAccountDAO(Database database) => _database = database;

    public bool Exists(string stk) => stk == "TEST123";
    public LoginAccountRecord? GetLoginAccount(string accountNumber) =>
        accountNumber == "TEST123" ? new() { Password = "1234", Status = "ACTIVE" } : null;
    public IReadOnlyList<RoleRecord> GetActiveRoles(string accountNumber) =>
        accountNumber == "TEST123" ? [new() { Id = 1, RoleName = "Customer" }] : [];
    public IReadOnlyList<RoleRecord> GetRolesWithPermission(string accountNumber, string permissionCode) =>
        GetActiveRoles(accountNumber);
    public IReadOnlyList<AbacRule> GetAbacRules(long roleId, string actionCode) => [];
    private static int NextTransactionId(OracleConnection conn, OracleTransaction tran) =>
        conn.ExecuteScalar<int>("SELECT seq_giao_dich.NEXTVAL FROM dual", transaction: tran);

    // Tạo tài khoản
    public void CreateAccount(CreateAccountData account)
    {
        string ten = account.Name;
        string sdt = account.Phone;
        string email = account.Email;
        string ngaysinh = account.DateOfBirth;
        string? diachi = account.Address;
        string stk = account.AccountNumber;
        string mk = account.Password;

        using OracleConnection conn = _database.GetConnection();
        using OracleTransaction trann = conn.BeginTransaction();
        try
        {
            int maKh = conn.ExecuteScalar<int>("SELECT seq_khach_hang.NEXTVAL FROM dual", transaction: trann);

            conn.Execute(
                @"INSERT INTO khach_hang(MAKH,HOTEN,SDT,EMAIL,NGAYSINH,DIACHI)
                  VALUES (:maKh,:ten,:sdt,:email,TO_DATE(:ngaysinh,'dd/MM/YYYY'),:diachi)",
                new { maKh, ten, sdt, email, ngaysinh, diachi }, trann);

            conn.Execute(
                "INSERT INTO tai_khoan (SOTK,MAKH,MATKHAU) VALUES (:stk,:maKh,:mk)",
                new { stk, maKh, mk }, trann);

            trann.Commit();
        }
        catch
        {
            trann.Rollback();
            throw;
        }
    }

    //Ghi 1 dòng số dư sau giao dịch cho 1 tài khoản, gắn với 1 mã giao dịch (maGd)
    private void BalanceAfterTranaction(OracleConnection conn, OracleTransaction tran, int maGd, string stk, decimal soDuMoi)
    {
        conn.Execute(
            "INSERT INTO LICH_SU_SO_DU (MASODU,MAGD,SOTK,SODUSAUGD) VALUES (seq_so_du_sau_gd.NEXTVAL,:maGd,:stk,:soDu)",
            new { maGd, stk, soDu = soDuMoi }, tran);
    }

    //Cộng/trừ số dư 1 tài khoản, trả về số dư mới luôn (dùng RETURNING, tránh phải SELECT lại)
    //Dapper không trực tiếp trả về output parameter qua kết quả Execute, nên dùng DynamicParameters
    //để khai báo :soDuMoi là tham số OUTPUT rồi đọc lại bằng p.Get<decimal>(...)
    private decimal UpdateBalance(OracleConnection conn, OracleTransaction tran, string stk, decimal a)
    {
        var p = new DynamicParameters();
        p.Add(":delta", a);
        p.Add(":stk", stk);
        p.Add(":soDuMoi", dbType: DbType.Decimal, direction: ParameterDirection.Output);

        conn.Execute(
            "UPDATE TAI_KHOAN SET SODU = SODU + :delta WHERE SOTK = :stk RETURNING SODU INTO :soDuMoi",
            p, tran);

        return p.Get<decimal>(":soDuMoi");
    }

    //chuyen tien - 1 dong GIAO_DICH + 2 dong SO_DU_SAU_GD (ben gui, ben nhan), cung 1 transaction
    public BalanceOperationResult TryTransferMoney(string stk1, string stk2, decimal a)
    {
        using OracleConnection conn = _database.GetConnection();
        using OracleTransaction trann = conn.BeginTransaction();
        try
        {
            decimal balance = conn.ExecuteScalar<decimal>(
                "SELECT SODU FROM TAI_KHOAN WHERE SOTK = :stk FOR UPDATE",
                new { stk = stk1 }, trann);
            if (balance < a)
            {
                trann.Rollback();
                return BalanceOperationResult.InsufficientBalance;
            }

            decimal soDuStk1 = UpdateBalance(conn, trann, stk1, -a);
            decimal soDuStk2 = UpdateBalance(conn, trann, stk2, a);

            int maGd = NextTransactionId(conn, trann);
            conn.Execute(
                "INSERT INTO GIAO_DICH (MAGD,SOTK,SOTK_DOI,LOAIGD,SOTIEN) VALUES (:maGd,:stk1,:stk2,'CHUYEN',:a)",
                new { maGd, stk1, stk2, a }, trann);

            BalanceAfterTranaction(conn, trann, maGd, stk1, soDuStk1);
            BalanceAfterTranaction(conn, trann, maGd, stk2, soDuStk2);

            trann.Commit();
            return BalanceOperationResult.Success;
        }
        catch
        {
            trann.Rollback();
            throw;
        }
    }
    // chuyen tien bang procedure
    public void TransferMoney1(string stk1, string stk2, decimal a)
    {
        using OracleConnection conn = _database.GetConnection();
        var p = new DynamicParameters();
        p.Add(":p_stk1", stk1);
        p.Add(":p_stk2", stk2);
        p.Add(":p_sotien", a);

        conn.Execute("sp_chuyen_tien", p, commandType: CommandType.StoredProcedure);
    }

    //Nạp tiền - 1 dong GIAO_DICH + 1 dong SO_DU_SAU_GD, cung 1 transaction
    public BalanceOperationResult Deposit(string actorAccountNumber, string stk, decimal a)
    {
        using OracleConnection conn = _database.GetConnection();
        using OracleTransaction trann = conn.BeginTransaction();
        try
        {
            decimal soDuMoi = UpdateBalance(conn, trann, stk, a);

            int maGd = NextTransactionId(conn, trann);
            conn.Execute(
                "INSERT INTO GIAO_DICH (MAGD,SOTK,SOTK_DOI,LOAIGD,SOTIEN) VALUES (:maGd,:stk,NULL,'NAP',:a)",
                new { maGd, stk, a }, trann);

            BalanceAfterTranaction(conn, trann, maGd, stk, soDuMoi);
            trann.Commit();
            return BalanceOperationResult.Success;
        }
        catch
        {
            trann.Rollback();
            throw;
        }
    }

    public decimal GetBalance(string stk)
    {
        using OracleConnection conn = _database.GetConnection();
        return conn.ExecuteScalar<decimal>("SELECT sodu FROM tai_khoan WHERE SOTK=:stk", new { stk });
    }
    public void Withdraw1(string stk, decimal a)
    {
        using OracleConnection conn = _database.GetConnection();
        var p = new DynamicParameters();
        p.Add(":p_stk", stk);
        p.Add(":p_sotien", a);
        conn.Execute("sp_rut_tien", p, commandType: CommandType.StoredProcedure);

    }
    //Rut tien - 1 dong GIAO_DICH + 1 dong SO_DU_SAU_GD, cung 1 transaction
    public BalanceOperationResult TryWithdraw(string stk, decimal a)
    {
        using OracleConnection conn = _database.GetConnection();
        using OracleTransaction trann = conn.BeginTransaction();
        try
        {
            decimal balance = conn.ExecuteScalar<decimal>(
                "SELECT SODU FROM TAI_KHOAN WHERE SOTK = :stk FOR UPDATE",
                new { stk }, trann);
            if (balance < a)
            {
                trann.Rollback();
                return BalanceOperationResult.InsufficientBalance;
            }

            decimal soDuMoi = UpdateBalance(conn, trann, stk, -a);

            int maGd = NextTransactionId(conn, trann);
            conn.Execute(
                "INSERT INTO GIAO_DICH (MAGD,SOTK,SOTK_DOI,LOAIGD,SOTIEN) VALUES (:maGd,:stk,NULL,'RUT',:a)",
                new { maGd, stk, a }, trann);

            BalanceAfterTranaction(conn, trann, maGd, stk, soDuMoi);
            trann.Commit();
            return BalanceOperationResult.Success;
        }
        catch
        {
            trann.Rollback();
            throw;
        }
    }

    public AccountRecord? GetAccountInfor(string stk)
    {
        using OracleConnection conn = _database.GetConnection();

        string sql = @"SELECT tk.SOTK as AccountNumber, kh.HOTEN as FullName, kh.SDT as Phone, kh.EMAIL, kh.NGAYSINH as DateOfBirth, kh.DIACHI as Address, tk.SODU as Balance
                       FROM TAI_KHOAN tk
                       JOIN KHACH_HANG kh ON tk.MAKH = kh.MAKH
                       WHERE tk.SOTK = :stk";

        return conn.QueryFirstOrDefault<AccountRecord>(sql, new { stk });
    }


    public List<TransactionHistoryRecord> GetTransactionHistory(string stk)
    {
        using OracleConnection conn = _database.GetConnection();
        string sql = @"SELECT gd.MAGD as TransactionId, gd.SOTK as AccountNumber, gd.SOTK_DOI as CounterAccount, gd.LOAIGD as TransactionType, gd.SOTIEN as Amount, 0 as BalanceBefore, ls.SODUSAUGD as BalanceAfter, gd.THOIGIANGD as TransactionDate
                        FROM GIAO_DICH gd
                        JOIN LICH_SU_SO_DU ls ON ls.MAGD = gd.MAGD AND ls.SOTK = :stk1
                        WHERE gd.SOTK = :stk2 OR gd.SOTK_DOI = :stk3
                        ORDER BY gd.MAGD ASC";

        return conn.Query<TransactionHistoryRecord>(sql, new { stk1 = stk, stk2 = stk, stk3 = stk }).ToList();
    }
}
