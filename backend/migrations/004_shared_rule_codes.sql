-- After 003_link_table_keys.sql. Rename only rules assigned to multiple roles.
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
WHENEVER OSERROR EXIT FAILURE ROLLBACK

DECLARE
    new_code abac_rules.rule_code%TYPE;
BEGIN
    LOCK TABLE abac_rules IN EXCLUSIVE MODE NOWAIT;
    LOCK TABLE role_abac_rules IN EXCLUSIVE MODE NOWAIT;

    FOR rule IN (
        SELECT rule_code FROM role_abac_rules
        WHERE REGEXP_LIKE(rule_code, '^[ACV]_')
        GROUP BY rule_code
        HAVING COUNT(DISTINCT role_id) > 1
        ORDER BY rule_code
    ) LOOP
        new_code := CASE SUBSTR(rule.rule_code, 3)
            WHEN 'SCOPE' THEN 'OWN_ACCOUNT_SCOPE'
            WHEN 'AFTER_17' THEN 'TRANSFER_AFTER_17'
            ELSE SUBSTR(rule.rule_code, 3)
        END;

        -- The foreign key is immediate. Create the new parent before moving its links.
        -- A name collision fails the transaction instead of merging distinct rules.
        INSERT INTO abac_rules (rule_code, action_code, rule_type, numeric_value,
                                text_value, start_minute, is_active, description)
        SELECT new_code, action_code, rule_type, numeric_value,
               text_value, start_minute, is_active, description
        FROM abac_rules WHERE rule_code = rule.rule_code;

        UPDATE role_abac_rules SET rule_code = new_code WHERE rule_code = rule.rule_code;
        DELETE FROM abac_rules WHERE rule_code = rule.rule_code;
    END LOOP;
END;
/
COMMIT;
