-- Read-only. Run with F5 to inspect each assignment by business name or code.
SELECT a.account_number, r.role_name
FROM account_roles ar
JOIN accounts a ON a.id = ar.account_id
JOIN roles r ON r.id = ar.role_id
ORDER BY a.account_number, r.role_name;

SELECT r.role_name, p.permission_code, p.description
FROM role_permissions rp
JOIN roles r ON r.id = rp.role_id
JOIN permissions p ON p.permission_code = rp.permission_code
ORDER BY r.role_name, p.permission_code;

SELECT r.role_name, b.rule_code, b.action_code, b.rule_type, b.is_active
FROM role_abac_rules rr
JOIN roles r ON r.id = rr.role_id
JOIN abac_rules b ON b.rule_code = rr.rule_code
ORDER BY r.role_name, b.action_code, b.rule_code;
