using Microsoft.AspNetCore.Mvc;
using HuanBank.Api.Services;
using HuanBank.Api.Model.Responses;
using Microsoft.AspNetCore.Authorization;
using HuanBank.Api.Authorization;
namespace HuanBank.Api.Controller;

[ApiController]
[Route("[controller]")]
public class AccountController : ControllerBase
{
    private readonly IBankService _qlnh;
    private readonly ILogger<AccountController> _logger;

    public AccountController(IBankService qlnh, ILogger<AccountController> logger)
    {
        _qlnh = qlnh;
        _logger = logger;
    }
    [HttpGet("{accountNumber}/AccountInfo")]
    [Authorize(Policy = BankPermissions.ViewAccount)]
    public IActionResult GetAccountInfoByNumber(string accountNumber) => GetAccountInfoCore(accountNumber);

    private IActionResult GetAccountInfoCore(string accountNumber)
    {
        if (!_qlnh.AccountExists(accountNumber))
            return NotFound(new { message = "Không tìm thấy tài khoản." });

        var kq = _qlnh.GetAccountInfor(accountNumber);
        if (kq == null) return NotFound(new { message = "Không tìm thấy tài khoản." });

        return Ok(new AccountInfoResponse
        {
            AccountNumber = kq.AccountNumber,
            FullName = kq.FullName,
            Phone = kq.Phone,
            Email = kq.Email,
            DateOfBirth = kq.DateOfBirth?.ToString("dd/MM/yyyy"),
            Address = kq.Address,
            Balance = kq.Balance
        });
    }
    [HttpGet("{accountNumber}/Balance")]
    [Authorize(Policy = BankPermissions.ViewBalance)]
    public IActionResult GetBalanceByNumber(string accountNumber) => GetBalanceCore(accountNumber);

    private IActionResult GetBalanceCore(string accountNumber)
    {
        if (!_qlnh.AccountExists(accountNumber))
            return NotFound(new { message = "Không tìm thấy tài khoản." });

        var kq = _qlnh.GetBalance(accountNumber);
        _logger.LogInformation("Xem so du - Xem so du {AccountNumber} thanh cong", accountNumber);
        return Ok(new BalanceResponse
        {
            Stk = accountNumber,
            SoDu = kq
        });
    }
    [HttpGet("{accountNumber}/TransactionHistory")]
    [Authorize(Policy = BankPermissions.ViewHistory)]
    public IActionResult GetTransactionHistoryByNumber(string accountNumber) => GetTransactionHistoryCore(accountNumber);

    private IActionResult GetTransactionHistoryCore(string accountNumber)
    {
        if (!_qlnh.AccountExists(accountNumber))
            return NotFound(new { message = "Không tìm thấy tài khoản." });

        var kq = _qlnh.GetTransactionHistory(accountNumber);
        List<TransactionHistoryResponse> response = kq.Select(gd => new TransactionHistoryResponse
        {
            TransactionId = gd.TransactionId,
            AccountNumber = gd.AccountNumber,
            CounterAccount = gd.CounterAccount,
            TransactionType = gd.TransactionType,
            Amount = gd.Amount,
            BalanceBefore = gd.BalanceBefore,
            BalanceAfter = gd.BalanceAfter,
            TransactionDate = gd.TransactionDate,
            Direction = gd.Direction
        }).ToList();

        return Ok(response);
    }
}
