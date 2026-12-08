using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using HuanBank.Api.Services;
using HuanBank.Api.Services.Models;
using HuanBank.Api.Model.Request;
using HuanBank.Api.Result;
using HuanBank.Api.Authorization;
namespace HuanBank.Api.Controller;

[ApiController]
[Route("[controller]")]
[Authorize]
public class TransactionController : ControllerBase
{
    private readonly IBankService _qlnh;
    public TransactionController(IBankService _qlnh)
    {
        this._qlnh = _qlnh;
    }
    private string CurrentStk => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    [HttpPost("{accountNumber}/Deposit")]
    [Authorize(Policy = BankPermissions.Deposit)]
    public IActionResult Deposit(string accountNumber, [FromBody] DepositRequest req)
    {
        var kq = _qlnh.Deposit(CurrentStk, accountNumber, req.Amount);
        return kq switch
        {
            { Code: TransactionCodes.AccountNotFound } => NotFound(kq),
            { Code: TransactionCodes.PolicyDenied } => StatusCode(403, kq),
            { Code: TransactionCodes.InvalidAmount } => BadRequest(kq),
            { Code: TransactionCodes.Success } =>
                Ok(new { kq.Code, kq.Message, soDu = _qlnh.GetBalance(accountNumber) }),
            _ => throw new InvalidOperationException($"Unexpected operation result: {kq}.")
        };
    }
    [HttpPost("Withdraw")]
    [Authorize(Policy = BankPermissions.Withdraw)]
    public IActionResult Withdraw([FromBody] WithdrawRequest req)
    {
        var kq = _qlnh.Withdraw(CurrentStk, req.Amount);
        return kq switch
        {
            { Code: TransactionCodes.Success } => Ok(kq),
            { Code: TransactionCodes.AccountNotFound } => NotFound(kq),
            { Code: TransactionCodes.PolicyDenied } => StatusCode(403, kq),
            { Code: TransactionCodes.InvalidAmount or TransactionCodes.InsufficientBalance } => BadRequest(kq),
            _ => throw new InvalidOperationException($"Unexpected operation result: {kq}.")
        };
    }
    [HttpPost("TransferMoney")]
    [Authorize(Policy = BankPermissions.Transfer)]
    public IActionResult TransferMoney([FromBody] TransferRequest req)
    {
        var kq = _qlnh.TransferMoney(CurrentStk, req.CounterAccount, req.Amount);
        return kq switch
        {
            { Code: TransactionCodes.Success } => Ok(kq),
            { Code: TransactionCodes.AccountNotFound } => NotFound(kq),
            { Code: TransactionCodes.PolicyDenied } => StatusCode(403, kq),
            { Code: TransactionCodes.InvalidAmount or TransactionCodes.InsufficientBalance or TransactionCodes.CannotTransferToSelf } => BadRequest(kq),
            _ => throw new InvalidOperationException($"Unexpected operation result: {kq}.")
        };
    }
}
