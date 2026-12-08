using System.Security.Claims;
using HuanBank.Api.DAO;
using Microsoft.AspNetCore.Authorization;

namespace HuanBank.Api.Authorization;

public sealed record PermissionRequirement(string PermissionCode) : IAuthorizationRequirement;

public sealed class PermissionHandler(
    IAccountDAO accountDao,
    IHttpContextAccessor httpContextAccessor,
    ILogger<PermissionHandler> logger)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var accountNumber = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (context.User.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(accountNumber))
            return Task.CompletedTask;

        var routeAccount = httpContextAccessor.HttpContext?.Request.RouteValues["accountNumber"]?.ToString();
        var needsAccountScope = requirement.PermissionCode is
            BankPermissions.ViewAccount or BankPermissions.ViewBalance or
            BankPermissions.ViewHistory or BankPermissions.Deposit;
        var roles = accountDao.GetRolesWithPermission(accountNumber, requirement.PermissionCode);
        var denial = needsAccountScope && string.IsNullOrWhiteSpace(routeAccount)
            ? "Thiếu số tài khoản cần kiểm tra quyền truy cập."
            : AbacEvaluator.GetRoleDenialReason(roles, requirement.PermissionCode, role => needsAccountScope
                ? AbacEvaluator.GetAccountScopeDenialReason(
                    accountDao.GetAbacRules(role.Id, AbacActions.AccountAccess), accountNumber, routeAccount!)
                : null);
        if (denial is null)
            context.Succeed(requirement);
        else
        {
            logger.LogWarning("Quyền {Permission} bị từ chối. Người thực hiện {Actor}, tài khoản đích {Target}. {Reason}",
                requirement.PermissionCode, accountNumber, routeAccount, denial);
            context.Fail(new AuthorizationFailureReason(this, denial));
        }
        return Task.CompletedTask;
    }
}
