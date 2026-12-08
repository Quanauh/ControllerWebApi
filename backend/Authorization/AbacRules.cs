using System.Globalization;
using HuanBank.Api.DAO.Models;

namespace HuanBank.Api.Authorization;

public static class AbacActions
{
    public const string AccountAccess = "ACCOUNT_ACCESS";
    public const string Deposit = "DEPOSIT";
    public const string Withdraw = "WITHDRAW";
    public const string Transfer = "TRANSFER";
}

public static class AbacRuleTypes
{
    public const string AccountScope = "ACCOUNT_SCOPE";
    public const string MaxDailyAmount = "MAX_DAILY_AMOUNT";
    public const string MinSingleAmount = "MIN_SINGLE_AMOUNT";
    public const string MaxSingleAmount = "MAX_SINGLE_AMOUNT";
    public const string MaxAfterTime = "MAX_AFTER_TIME";
    public const string MaxDailyCount = "MAX_DAILY_COUNT";
}

public sealed class AbacRule
{
    public string RuleCode { get; set; } = "";
    public string? Description { get; set; }
    public string RuleType { get; set; } = "";
    public decimal? NumericValue { get; set; }
    public string? TextValue { get; set; }
    public int? StartMinute { get; set; }
}

public static class AbacEvaluator
{
    public static bool CanApplyAmountRules(
        IReadOnlyCollection<AbacRule> rules,
        decimal amount,
        decimal amountToday) =>
        GetAmountDenialReason(rules, amount, amountToday) is null;

    public static string? GetAmountDenialReason(
        IReadOnlyCollection<AbacRule> rules,
        decimal amount,
        decimal amountToday)
    {
        if (amount <= 0)
            return "Số tiền phải lớn hơn 0.";

        return GetRuleDenialReason(rules, rule => PassesAmountRule(rule, amount, amountToday),
            rule => DescribeLimit(rule, amount, amountToday));
    }

    private static bool PassesAmountRule(AbacRule rule, decimal amount, decimal amountToday) =>
        rule.RuleType switch
        {
            AbacRuleTypes.MaxDailyAmount =>
                rule.NumericValue is >= 0 && amountToday + amount <= rule.NumericValue,
            AbacRuleTypes.MinSingleAmount =>
                rule.NumericValue is >= 0 && amount > rule.NumericValue,
            _ => false
        };

    public static bool CanAccessAccount(
        IReadOnlyCollection<AbacRule> rules,
        string subjectAccount,
        string targetAccount) =>
        GetAccountScopeDenialReason(rules, subjectAccount, targetAccount) is null;

    public static bool CanAccessOtherAccounts(IReadOnlyCollection<AbacRule> rules) =>
        rules.Count > 0 && rules.All(AllowsAnyAccount);

    private static bool AllowsAnyAccount(AbacRule rule) =>
        rule.RuleType == AbacRuleTypes.AccountScope && rule.TextValue == "ANY";

    public static string? GetAccountScopeDenialReason(
        IReadOnlyCollection<AbacRule> rules,
        string subjectAccount,
        string targetAccount)
    {
        if (string.IsNullOrWhiteSpace(subjectAccount) || string.IsNullOrWhiteSpace(targetAccount))
            return "Thiếu số tài khoản cần kiểm tra quyền truy cập.";

        return GetRuleDenialReason(rules, rule => PassesAccountScopeRule(rule, subjectAccount, targetAccount),
            rule => rule.TextValue == "OWN" ? "Bạn chỉ được thao tác trên tài khoản của mình." : "Phạm vi tài khoản chưa được cấu hình hợp lệ.");
    }

    private static bool PassesAccountScopeRule(AbacRule rule, string subjectAccount, string targetAccount) =>
        AllowsAnyAccount(rule) ||
        (rule.RuleType == AbacRuleTypes.AccountScope && rule.TextValue == "OWN" &&
         string.Equals(subjectAccount, targetAccount, StringComparison.Ordinal));

    public static string? GetRoleDenialReason(IReadOnlyList<RoleRecord> roles, string permission,
        Func<RoleRecord, string?> checkRole)
    {
        if (roles.Count == 0)
            return $"Tài khoản chưa được cấp quyền {permission}.";

        var failures = new List<string>();
        foreach (var role in roles)
        {
            var reason = checkRole(role);
            if (reason is null) return null;
            failures.Add($"{role.RoleName}: {reason}");
        }
        return string.Join(" | ", failures);
    }

    private static string? GetRuleDenialReason(IReadOnlyCollection<AbacRule> rules,
        Func<AbacRule, bool> passes, Func<AbacRule, string> explain)
    {
        if (rules.Count == 0)
            return "Chưa cấu hình quy tắc đang hoạt động cho thao tác này.";

        var failures = rules.Where(rule => !passes(rule)).Select(rule =>
        {
            var description = string.IsNullOrWhiteSpace(rule.Description) ? "" : $" {rule.Description.Trim()}";
            return $"{explain(rule)} [{rule.RuleCode}]{description}";
        }).ToArray();
        return failures.Length == 0 ? null : string.Join(" | ", failures);
    }

    private static string Money(decimal amount) =>
        amount.ToString("#,0.##", CultureInfo.GetCultureInfo("vi-VN")) + " ₫";

    private static string DescribeLimit(AbacRule rule, decimal amount, decimal used,
        int count = 0, DateTime time = default)
    {
        if (rule.NumericValue is not decimal limit)
            return "Quy tắc chưa có giá trị giới hạn hợp lệ.";
        return rule.RuleType switch
        {
            AbacRuleTypes.MinSingleAmount => $"Số tiền {Money(amount)} phải lớn hơn {Money(limit)}.",
            AbacRuleTypes.MaxSingleAmount => $"Số tiền {Money(amount)} vượt hạn mức mỗi giao dịch {Money(limit)}.",
            AbacRuleTypes.MaxDailyAmount => $"Đã giao dịch {Money(used)} hôm nay. Thêm {Money(amount)} sẽ vượt hạn mức ngày {Money(limit)}.",
            AbacRuleTypes.MaxAfterTime when rule.StartMinute is >= 0 and <= 1439 =>
                $"Từ {rule.StartMinute / 60:00}:{rule.StartMinute % 60:00}, hạn mức là {Money(limit)}. Yêu cầu lúc {time:HH:mm} là {Money(amount)}.",
            AbacRuleTypes.MaxDailyCount => $"Đã chuyển {count} lần hôm nay. Hạn mức là {limit:0} lần/ngày.",
            _ => $"Cấu hình quy tắc {rule.RuleType} không hợp lệ."
        };
    }

    public static bool CanTransfer(
        IReadOnlyCollection<AbacRule> rules,
        decimal amount,
        decimal transferredToday,
        int transfersToday,
        DateTime businessTime) =>
        GetTransferDenialReason(rules, amount, transferredToday, transfersToday, businessTime) is null;

    public static string? GetTransferDenialReason(IReadOnlyCollection<AbacRule> rules, decimal amount,
        decimal transferredToday, int transfersToday, DateTime businessTime)
    {
        if (amount <= 0)
            return "Số tiền phải lớn hơn 0.";

        var currentMinute = businessTime.Hour * 60 + businessTime.Minute;
        return GetRuleDenialReason(rules, rule => rule.RuleType switch
        {
            AbacRuleTypes.MaxDailyAmount =>
                rule.NumericValue is >= 0 && transferredToday + amount <= rule.NumericValue,
            AbacRuleTypes.MaxSingleAmount =>
                rule.NumericValue is > 0 && amount <= rule.NumericValue,
            AbacRuleTypes.MinSingleAmount =>
                rule.NumericValue is >= 0 && amount > rule.NumericValue,
            AbacRuleTypes.MaxAfterTime =>
                rule.NumericValue is > 0 && rule.StartMinute is >= 0 and <= 1439 &&
                (currentMinute < rule.StartMinute || amount <= rule.NumericValue),
            AbacRuleTypes.MaxDailyCount =>
                rule.NumericValue is > 0 &&
                rule.NumericValue == decimal.Truncate(rule.NumericValue.Value) &&
                transfersToday + 1 <= rule.NumericValue,
            _ => false
        }, rule => DescribeLimit(rule, amount, transferredToday, transfersToday, businessTime));
    }
}
