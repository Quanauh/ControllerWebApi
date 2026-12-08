-- After 003: give catalog rows an ID, while junctions still reference the unique code.
-- Run with policy writers stopped. Each DDL step can be resumed.
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
WHENEVER OSERROR EXIT FAILURE ROLLBACK
SET SQLBLANKLINES ON

DECLARE
    PROCEDURE restore_id(parent_table VARCHAR2, code_col VARCHAR2, seq_name VARCHAR2,
                         child_table VARCHAR2, fk_name VARCHAR2, old_pk VARCHAR2,
                         code_key VARCHAR2, id_key VARCHAR2) IS
        n NUMBER;
        FUNCTION has_constraint(k VARCHAR2) RETURN BOOLEAN IS
            found NUMBER;
        BEGIN
            SELECT COUNT(*) INTO found FROM user_constraints WHERE constraint_name=k;
            RETURN found>0;
        END;
    BEGIN
        SELECT COUNT(*) INTO n FROM user_tab_columns WHERE table_name=parent_table AND column_name='ID';
        IF n=0 THEN
            EXECUTE IMMEDIATE 'ALTER TABLE '||parent_table||' ADD (id NUMBER)';
        END IF;
        IF NOT has_constraint(id_key) THEN
            EXECUTE IMMEDIATE 'UPDATE '||parent_table||' SET id='||seq_name||'.NEXTVAL WHERE id IS NULL';
            EXECUTE IMMEDIATE 'ALTER TABLE '||parent_table||' MODIFY (id DEFAULT '||seq_name||'.NEXTVAL)';
        END IF;

        IF has_constraint(old_pk) THEN
            IF has_constraint(fk_name) THEN
                EXECUTE IMMEDIATE 'ALTER TABLE '||child_table||' DROP CONSTRAINT '||fk_name;
            END IF;
            EXECUTE IMMEDIATE 'ALTER TABLE '||parent_table||' DROP PRIMARY KEY KEEP INDEX';
        END IF;
        IF NOT has_constraint(code_key) THEN
            EXECUTE IMMEDIATE 'ALTER TABLE '||parent_table||' ADD CONSTRAINT '||code_key||
                ' UNIQUE ('||code_col||') USING INDEX '||code_key;
        END IF;
        IF NOT has_constraint(fk_name) THEN
            EXECUTE IMMEDIATE 'ALTER TABLE '||child_table||' ADD CONSTRAINT '||fk_name||
                ' FOREIGN KEY ('||code_col||') REFERENCES '||parent_table||'('||code_col||')';
        END IF;
        IF NOT has_constraint(id_key) THEN
            EXECUTE IMMEDIATE 'ALTER TABLE '||parent_table||' ADD CONSTRAINT '||id_key||' PRIMARY KEY (id)';
        END IF;
    END;
BEGIN
    restore_id('ABAC_RULES','RULE_CODE','SEQ_ABAC_RULE_IDS','ROLE_ABAC_RULES','FK_RAR_RULE_CODE',
               'PK_ABAC_RULE_CODE','UQ_ABAC_RULE_CODE','PK_ABAC_RULES_ID');
    restore_id('PERMISSIONS','PERMISSION_CODE','SEQ_PERMISSION_IDS','ROLE_PERMISSIONS','FK_RP_PERMISSION_CODE',
               'PK_PERMISSIONS_CODE','UQ_PERMISSIONS_CODE','PK_PERMISSIONS_ID');
END;
/
