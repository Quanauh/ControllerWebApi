-- Compact the historical role assignments after migrations 001-007.
-- The active policy definitions and role assignments are read-only inputs.
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
WHENEVER OSERROR EXIT FAILURE ROLLBACK
SET SQLBLANKLINES ON

DECLARE
    legacy_columns NUMBER;
    ambiguous_rows NUMBER;
    n NUMBER;
    matches_sql CONSTANT VARCHAR2(2000) := q'[
        FROM abac_rules_pre_share b
        JOIN role_abac_rules m ON m.role_id = b.role_id
        JOIN abac_rules a ON a.rule_code = m.rule_code
        WHERE a.action_code = b.action_code AND a.rule_type = b.rule_type
          AND DECODE(a.numeric_value,b.numeric_value,1,0) = 1
          AND DECODE(a.text_value,b.text_value,1,0) = 1
          AND DECODE(a.start_minute,b.start_minute,1,0) = 1
          AND a.is_active = b.is_active
          AND DECODE(a.description,b.description,1,0) = 1]';
BEGIN
    SELECT COUNT(*) INTO legacy_columns FROM user_tab_columns
    WHERE table_name = 'ABAC_RULES_PRE_SHARE' AND column_name = 'ACTION_CODE';
    IF legacy_columns > 0 THEN
        LOCK TABLE abac_rules, role_abac_rules IN SHARE MODE NOWAIT;
        LOCK TABLE abac_rules_pre_share IN EXCLUSIVE MODE NOWAIT;
        EXECUTE IMMEDIATE 'WITH matches AS (SELECT b.rowid AS rid '||matches_sql||')
            SELECT COUNT(*) FROM abac_rules_pre_share p
            WHERE (SELECT COUNT(*) FROM matches m WHERE m.rid=p.rowid) <> 1'
            INTO ambiguous_rows;
        IF ambiguous_rows <> 0 THEN
            RAISE_APPLICATION_ERROR(-20008,'Historical assignment has no unique matching rule.');
        END IF;
        EXECUTE IMMEDIATE 'MERGE INTO abac_rules_pre_share p
            USING (SELECT b.rowid rid, a.rule_code '||matches_sql||') src
            ON (p.rowid=src.rid) WHEN MATCHED THEN UPDATE SET p.rule_code=src.rule_code';
    END IF;

    SELECT COUNT(*) INTO n FROM user_constraints
    WHERE table_name='ABAC_RULES_PRE_SHARE' AND constraint_name='PK_ABAC_PRE_SHARE';
    IF n=0 THEN
        EXECUTE IMMEDIATE 'ALTER TABLE abac_rules_pre_share ADD CONSTRAINT pk_abac_pre_share PRIMARY KEY (id)';
    END IF;
    SELECT COUNT(*) INTO n FROM user_constraints
    WHERE table_name='ABAC_RULES_PRE_SHARE' AND constraint_name='UQ_ABAC_PRE_ROLE_RULE';
    IF n=0 THEN
        EXECUTE IMMEDIATE 'ALTER TABLE abac_rules_pre_share ADD CONSTRAINT uq_abac_pre_role_rule UNIQUE (role_id,rule_code)';
    END IF;
    IF legacy_columns > 0 THEN
        EXECUTE IMMEDIATE 'ALTER TABLE abac_rules_pre_share DROP
            (action_code,rule_type,numeric_value,text_value,start_minute,is_active,description)';
    END IF;
END;
/
