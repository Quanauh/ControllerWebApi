-- Return to the original row-per-account layout. Run with transaction writers stopped.
-- Keep the original Oracle table, its data types, defaults, account FKs and daily-usage index.
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
WHENEVER OSERROR EXIT FAILURE ROLLBACK
SET SQLBLANKLINES ON

DECLARE
    cols CONSTANT VARCHAR2(250) :=
        'transaction_id,account_number,counterpart_account_number,transaction_type,amount,balance_before,balance_after,transaction_date';
    live_rows CONSTANT VARCHAR2(2000) := q'[
        SELECT t.transaction_id, e.account_number,
               CASE WHEN e.account_number=t.account_number THEN t.counterpart_account_number ELSE t.account_number END,
               CASE WHEN t.transaction_type<>'TRANSFER' THEN t.transaction_type
                    WHEN e.account_number=t.account_number THEN 'TRANSFER_OUT' ELSE 'TRANSFER_IN' END,
               t.amount, e.balance_before, e.balance_after, e.entry_date
        FROM transactions t JOIN transaction_entries e ON e.transaction_id=t.transaction_id]';
    differences NUMBER;
    legacy_count NUMBER;
    live_count NUMBER;

    FUNCTION has_column(t VARCHAR2, col VARCHAR2) RETURN BOOLEAN IS
        n NUMBER;
    BEGIN
        SELECT COUNT(*) INTO n FROM user_tab_columns WHERE table_name=t AND column_name=col;
        RETURN n=1;
    END;
BEGIN
    IF has_column('TRANSACTIONS_PRE_005','BALANCE_BEFORE') AND has_column('TRANSACTIONS','TRANSACTION_ID') THEN
        IF has_column('TRANSACTIONS','BALANCE_BEFORE') OR NOT has_column('TRANSACTION_ENTRIES','ENTRY_DATE') THEN
            RAISE_APPLICATION_ERROR(-20001,'Unexpected transaction schema; inspect before restoring.');
        END IF;
        EXECUTE IMMEDIATE 'ALTER TABLE transactions READ ONLY';
        BEGIN
            EXECUTE IMMEDIATE 'ALTER TABLE transaction_entries READ ONLY';
            -- Reject missing or unrelated entries instead of publishing partial history.
            EXECUTE IMMEDIATE q'[SELECT COUNT(*) FROM transactions t WHERE
                NOT EXISTS (SELECT 1 FROM transaction_entries e WHERE e.transaction_id=t.transaction_id
                            AND e.account_number=t.account_number)
                OR (t.transaction_type='TRANSFER' AND NOT EXISTS
                    (SELECT 1 FROM transaction_entries e WHERE e.transaction_id=t.transaction_id
                     AND e.account_number=t.counterpart_account_number))
                OR (SELECT COUNT(*) FROM transaction_entries e WHERE e.transaction_id=t.transaction_id)
                    <> CASE t.transaction_type WHEN 'TRANSFER' THEN 2 ELSE 1 END]' INTO differences;
            IF differences<>0 THEN RAISE_APPLICATION_ERROR(-20002,'Inconsistent session entries.'); END IF;

            EXECUTE IMMEDIATE 'ALTER TABLE transactions_pre_005 READ WRITE';
            EXECUTE IMMEDIATE 'INSERT INTO transactions_pre_005 ('||cols||') '||live_rows||q'[
                WHERE NOT EXISTS (SELECT 1 FROM transactions_pre_005 b WHERE
                    b.transaction_id=t.transaction_id AND b.account_number=e.account_number)]';
            EXECUTE IMMEDIATE 'WITH live ('||cols||') AS ('||live_rows||'),
                restored AS (SELECT '||cols||' FROM transactions_pre_005)
                SELECT (SELECT COUNT(*) FROM (SELECT * FROM restored MINUS SELECT * FROM live))
                     + (SELECT COUNT(*) FROM (SELECT * FROM live MINUS SELECT * FROM restored)),
                    (SELECT COUNT(*) FROM restored), (SELECT COUNT(*) FROM live) FROM dual'
                INTO differences,legacy_count,live_count;
            IF differences<>0 OR legacy_count<>live_count THEN
                RAISE_APPLICATION_ERROR(-20003,'Restored rows and live history differ.');
            END IF;
            COMMIT;
        EXCEPTION WHEN OTHERS THEN
            ROLLBACK;
            EXECUTE IMMEDIATE 'ALTER TABLE transactions READ WRITE';
            EXECUTE IMMEDIATE 'ALTER TABLE transaction_entries READ WRITE';
            EXECUTE IMMEDIATE 'ALTER TABLE transactions_pre_005 READ ONLY';
            RAISE;
        END;
        EXECUTE IMMEDIATE 'ALTER TABLE transactions RENAME TO txn_sessions_007';
    END IF;

    -- Oracle commits each rename. These checks also resume an interrupted cutover.
    IF has_column('TRANSACTIONS_PRE_005','BALANCE_BEFORE') AND has_column('TXN_SESSIONS_007','TRANSACTION_ID') THEN
        EXECUTE IMMEDIATE 'ALTER TABLE transactions_pre_005 RENAME TO transactions';
    END IF;
    IF NOT has_column('TRANSACTIONS','BALANCE_BEFORE') THEN
        RAISE_APPLICATION_ERROR(-20004,'Original transaction table not found.');
    END IF;
    IF has_column('TRANSACTIONS','ID') THEN
        EXECUTE IMMEDIATE 'ALTER TABLE transactions DROP COLUMN id';
    END IF;
    IF has_column('TXN_SESSIONS_007','TRANSACTION_ID') THEN
        IF has_column('TRANSACTION_ENTRIES','ENTRY_DATE') THEN
            EXECUTE IMMEDIATE 'DROP TABLE transaction_entries';
        END IF;
        EXECUTE IMMEDIATE 'DROP TABLE txn_sessions_007';
    END IF;
END;
/
