using Microsoft.AspNetCore.Mvc;
using HuanBank.Api.Services;
using HuanBank.Api.Model.Request;
using HuanBank.Api.Result;
using HuanBank.Api.Services.Models;
using HuanBank.Api.Util;
namespace HuanBank.Api.Controller;

[ApiController]
[Route("[controller]")]
public class AuthController : ControllerBase
{
    private readonly IBankService _qlnh;
    private readonly TokenService tokenService;

    public AuthController(IBankService _qlnh, TokenService tokenService)
    {
        this._qlnh = _qlnh;
        this.tokenService = tokenService;
    }
    [HttpPost("Login")]
    public IActionResult Login([FromBody] LoginRequest req)
    {
        var kq = _qlnh.Login(req.stk, req.mk);
        return kq.Result switch
        {
            LoginResult.Success =>
                Ok(new
                {
                    message = "Dang nhap thanh cong",
                    token = tokenService.GenerateToken(req.stk),
                    kq.CanViewOtherAccounts,
                    kq.CanDepositToOtherAccounts
                }),
            LoginResult.AccountNotFound =>
                NotFound(new { message = "Không tìm thấy tài khoản." }),
            LoginResult.IncorrectPassword =>
                BadRequest(new { message = "Mật khẩu không đúng." }),
            LoginResult.AccountInactive =>
                StatusCode(403, new { message = "Tài khoản không hoạt động." }),
            LoginResult.InvalidRole =>
                StatusCode(403, new { message = "Tài khoản chưa được gán vai trò." }),
            _ => throw new InvalidOperationException($"Unexpected operation result: {kq}.")
        };
    }
    [HttpPost("Register")]
    public IActionResult Register([FromBody] RegisterRequest req)
    {
        var command = new RegisterAccountCommand
        {
            Name = req.Name,
            Phone = req.Phone,
            Email = req.Email,
            DateOfBirth = req.DateOfBirth,
            Address = req.Address,
            AccountNumber = req.AccountNumber,
            Password = req.Password
        };

        var kq = _qlnh.CreateAccount(command);
        return kq switch
        {
            RegistrationResult.Success =>
                Created($"/account/{req.AccountNumber}", new { message = "Tao tai khoan thanh cong", stk = req.AccountNumber }),
            RegistrationResult.MissingRequiredField =>
                BadRequest(new { message = "Vui lòng điền đầy đủ các thông tin bắt buộc." }),
            RegistrationResult.AccountAlreadyExists =>
                Conflict(new { message = "Số tài khoản đã được sử dụng." }),
            RegistrationResult.PhoneAlreadyExists =>
                Conflict(new { message = "Số điện thoại đã được sử dụng." }),
            RegistrationResult.EmailAlreadyExists =>
                Conflict(new { message = "Email đã được sử dụng." }),
            RegistrationResult.InvalidDate =>
                BadRequest(new { message = "Ngày sinh không hợp lệ. Vui lòng dùng định dạng ngày/tháng/năm." }),
            _ => throw new InvalidOperationException($"Unexpected operation result: {kq}.")
        };
    }
}

// public record LoginRequest(string stk,string mk);
