WHENEVER SQLERROR EXIT FAILURE ROLLBACK
WHENEVER OSERROR EXIT FAILURE ROLLBACK
SET SQLBLANKLINES ON

-- The rule-code FK survives the rekey. Never renumber a referenced numeric ID.
DECLARE
    first_id NUMBER;
    rule_count NUMBER;
    numeric_refs NUMBER;
    PROCEDURE restart_rule_sequence(next_id NUMBER) IS
        PRAGMA AUTONOMOUS_TRANSACTION;
    BEGIN
        -- Keep the caller's table lock across sequence DDL (which implicitly commits).
        EXECUTE IMMEDIATE 'ALTER SEQUENCE seq_abac_rule_ids RESTART START WITH '||TO_CHAR(next_id,'TM9');
    END;
BEGIN
    LOCK TABLE abac_rules IN EXCLUSIVE MODE NOWAIT;
    SELECT MIN(id), COUNT(*) INTO first_id, rule_count FROM abac_rules;
    IF first_id > rule_count THEN
        SELECT COUNT(*) INTO numeric_refs FROM all_constraints child
        JOIN user_cons_columns parent_col ON parent_col.constraint_name=child.r_constraint_name
        WHERE child.constraint_type='R' AND child.r_owner=USER
          AND parent_col.table_name='ABAC_RULES' AND parent_col.column_name='ID';
        IF numeric_refs<>0 THEN RAISE_APPLICATION_ERROR(-20001,'A foreign key references ABAC_RULES.ID'); END IF;
        MERGE INTO abac_rules dest USING (
            SELECT rule_code, ROW_NUMBER() OVER (ORDER BY id) new_id FROM abac_rules
        ) src ON (src.rule_code=dest.rule_code)
        WHEN MATCHED THEN UPDATE SET dest.id=src.new_id;
        restart_rule_sequence(rule_count+1);
    END IF;
    COMMIT;
END;
/

-- The historical role assignments keep their existing IDs and get their own generator.
DECLARE
    n NUMBER;
    next_id NUMBER;
BEGIN
    SELECT COUNT(*) INTO n FROM user_sequences WHERE sequence_name='SEQ_ABAC_PRE_SHARE_IDS';
    IF n=0 THEN
        SELECT NVL(MAX(id),0)+1 INTO next_id FROM abac_rules_pre_share;
        EXECUTE IMMEDIATE 'CREATE SEQUENCE seq_abac_pre_share_ids START WITH '||TO_CHAR(next_id,'TM9');
    END IF;
    EXECUTE IMMEDIATE 'ALTER TABLE abac_rules_pre_share MODIFY (id DEFAULT seq_abac_pre_share_ids.NEXTVAL)';
END;
/

DECLARE
    n NUMBER;
BEGIN
    SELECT COUNT(*) INTO n FROM user_tab_columns WHERE table_name='TRANSACTIONS' AND column_name='ID';
    IF n=0 THEN EXECUTE IMMEDIATE 'ALTER TABLE transactions ADD (id NUMBER)'; END IF;
    EXECUTE IMMEDIATE 'ALTER TABLE transactions MODIFY (id DEFAULT seq_transactions.NEXTVAL)';
END;
/

DECLARE
    missing NUMBER;
    first_allocated NUMBER;
    max_session_id NUMBER;
    next_value NUMBER;
    n NUMBER;
BEGIN
    LOCK TABLE transactions IN EXCLUSIVE MODE NOWAIT;
    SELECT COUNT(*)-COUNT(id), MIN(id), NVL(MAX(transaction_id),0)
    INTO missing, first_allocated, max_session_id FROM transactions;
    IF missing>0 THEN
        SELECT seq_transactions.NEXTVAL INTO next_value FROM dual;
        IF next_value<=GREATEST(missing,max_session_id) OR first_allocated<=missing THEN
            RAISE_APPLICATION_ERROR(-20002,'Reserved row IDs overlap the sequence or existing rows');
        END IF;
        MERGE INTO transactions dest USING (
            SELECT ROWID rid, ROW_NUMBER() OVER (ORDER BY transaction_id,
                CASE transaction_type WHEN 'TRANSFER_OUT' THEN 0 ELSE 1 END,
                account_number, ROWID) new_id
            FROM transactions WHERE id IS NULL
        ) src ON (dest.ROWID=src.rid)
        WHEN MATCHED THEN UPDATE SET dest.id=src.new_id;
    END IF;
    SELECT COUNT(*) INTO n FROM user_constraints c JOIN user_cons_columns k
      ON k.constraint_name=c.constraint_name WHERE c.table_name='TRANSACTIONS'
      AND c.constraint_type='P' AND k.column_name='ID';
    IF n=0 THEN EXECUTE IMMEDIATE 'ALTER TABLE transactions ADD CONSTRAINT pk_transactions_row PRIMARY KEY (id)'; END IF;
    COMMIT;
END;
/

-- Retire the unused row generator from before 007; SEQ_TRANSACTIONS is the
-- sole generator for this table. Refuse to remove it if another object uses it.
DECLARE
    n NUMBER;
    expr VARCHAR2(32767);
BEGIN
    SELECT COUNT(*) INTO n FROM user_sequences WHERE sequence_name='SEQ_TRANSACTION_ROW_IDS';
    IF n=0 THEN RETURN; END IF;
    SELECT COUNT(*) INTO n FROM all_dependencies WHERE referenced_owner=USER
      AND referenced_type='SEQUENCE' AND referenced_name='SEQ_TRANSACTION_ROW_IDS';
    IF n<>0 THEN RAISE_APPLICATION_ERROR(-20003,'Old row sequence still has dependencies'); END IF;
    FOR col IN (SELECT data_default FROM user_tab_columns WHERE default_length IS NOT NULL) LOOP
        expr:=col.data_default;
        IF INSTR(UPPER(expr),'SEQ_TRANSACTION_ROW_IDS')>0 THEN
            RAISE_APPLICATION_ERROR(-20004,'Column default still uses the old row sequence');
        END IF;
    END LOOP;
    EXECUTE IMMEDIATE 'DROP SEQUENCE seq_transaction_row_ids';
END;
/
