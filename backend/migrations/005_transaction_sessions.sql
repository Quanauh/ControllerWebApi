-- Run after 004, with transaction writers stopped. Oracle commits DDL.
-- The old table is retained read-only for comparison and recovery.
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
WHENEVER OSERROR EXIT FAILURE ROLLBACK
SET SQLBLANKLINES ON

DECLARE
    FUNCTION object_exists(objectname VARCHAR2, kind VARCHAR2) RETURN BOOLEAN IS
        n NUMBER;
    BEGIN
        SELECT COUNT(*) INTO n FROM user_objects WHERE object_name=objectname AND object_type=kind;
        RETURN n>0;
    END;

    PROCEDURE create_if_missing(objectname VARCHAR2, kind VARCHAR2, ddl VARCHAR2) IS
    BEGIN
        IF NOT object_exists(objectname, kind) THEN EXECUTE IMMEDIATE ddl; END IF;
    END;
BEGIN
    -- A crash between the two renames needs only the second rename.
    IF object_exists('TRANSACTIONS_PRE_005','TABLE') THEN
        IF object_exists('TXN_SESSIONS_005','TABLE') AND NOT object_exists('TRANSACTIONS','TABLE') THEN
            EXECUTE IMMEDIATE 'ALTER TABLE txn_sessions_005 RENAME TO transactions';
        ELSIF NOT object_exists('TRANSACTIONS','TABLE') OR NOT object_exists('TRANSACTION_ENTRIES','TABLE') THEN
            RAISE_APPLICATION_ERROR(-20004,'Incomplete transaction schema. Inspect the retained backup.');
        END IF;
        RETURN;
    END IF;

    EXECUTE IMMEDIATE q'[DECLARE
    invalid_rows NUMBER;
BEGIN
    SELECT COUNT(*) INTO invalid_rows FROM (
        SELECT transaction_id FROM transactions GROUP BY transaction_id
        HAVING NOT (
            (COUNT(*) = 1 AND MIN(transaction_type) IN ('DEPOSIT','WITHDRAW')) OR
            (COUNT(*) = 2 AND COUNT(DISTINCT account_number) = 2
             AND MIN(transaction_type) = 'TRANSFER_IN' AND MAX(transaction_type) = 'TRANSFER_OUT'
             AND MIN(amount) = MAX(amount)))
    );
    IF invalid_rows > 0 THEN RAISE_APPLICATION_ERROR(-20001,'Unexpected transaction groups'); END IF;

    SELECT COUNT(*) INTO invalid_rows FROM transactions o JOIN transactions i
        ON i.transaction_id=o.transaction_id AND i.transaction_type='TRANSFER_IN'
        WHERE o.transaction_type='TRANSFER_OUT' AND
          (DECODE(o.account_number,i.counterpart_account_number,1,0)=0 OR
           DECODE(i.account_number,o.counterpart_account_number,1,0)=0);
    IF invalid_rows > 0 THEN RAISE_APPLICATION_ERROR(-20002,'Transfer accounts disagree'); END IF;
END;]';

    create_if_missing('TXN_SESSIONS_005','TABLE',q'[CREATE TABLE txn_sessions_005 (
    transaction_id NUMBER CONSTRAINT pk_transaction_sessions PRIMARY KEY,
    account_number VARCHAR2(20) NOT NULL REFERENCES accounts(account_number),
    counterpart_account_number VARCHAR2(20) REFERENCES accounts(account_number),
    transaction_type VARCHAR2(15) NOT NULL CHECK (transaction_type IN ('DEPOSIT','WITHDRAW','TRANSFER')),
    amount NUMBER(18,2) NOT NULL,
    transaction_date TIMESTAMP(6) DEFAULT SYSTIMESTAMP,
    CHECK (transaction_type <> 'TRANSFER' OR
          (counterpart_account_number IS NOT NULL AND counterpart_account_number <> account_number))
) ORGANIZATION INDEX]');
    create_if_missing('TRANSACTION_ENTRIES','TABLE',q'[CREATE TABLE transaction_entries (
    transaction_id NUMBER NOT NULL REFERENCES txn_sessions_005(transaction_id),
    account_number VARCHAR2(20) NOT NULL REFERENCES accounts(account_number),
    balance_before NUMBER(18,2) NOT NULL,
    balance_after NUMBER(18,2) NOT NULL,
    entry_date TIMESTAMP(6) DEFAULT SYSTIMESTAMP,
    CONSTRAINT pk_transaction_entries PRIMARY KEY (transaction_id, account_number)
)]');
    create_if_missing('IX_ENTRY_ACCOUNT_HISTORY','INDEX',q'[CREATE INDEX ix_entry_account_history ON transaction_entries(account_number, transaction_id)]');
    create_if_missing('IX_SESSION_DAILY_USAGE','INDEX',q'[CREATE INDEX ix_session_daily_usage ON txn_sessions_005(account_number, transaction_type, transaction_date)]');

    EXECUTE IMMEDIATE 'ALTER TABLE transactions READ ONLY';
    BEGIN
        EXECUTE IMMEDIATE q'[INSERT INTO txn_sessions_005
    (transaction_id,account_number,counterpart_account_number,transaction_type,amount,transaction_date)
SELECT transaction_id,account_number,counterpart_account_number,
       CASE transaction_type WHEN 'TRANSFER_OUT' THEN 'TRANSFER' ELSE transaction_type END,
       amount,transaction_date FROM transactions o WHERE transaction_type <> 'TRANSFER_IN'
  AND NOT EXISTS (SELECT 1 FROM txn_sessions_005 t WHERE t.transaction_id=o.transaction_id)]';
        EXECUTE IMMEDIATE q'[INSERT INTO transaction_entries (transaction_id,account_number,balance_before,balance_after,entry_date)
SELECT transaction_id,account_number,balance_before,balance_after,transaction_date FROM transactions o
WHERE NOT EXISTS (SELECT 1 FROM transaction_entries e
                  WHERE e.transaction_id=o.transaction_id AND e.account_number=o.account_number)]';
        EXECUTE IMMEDIATE q'[DECLARE
    differences NUMBER;
BEGIN
    WITH original AS (
        SELECT transaction_id,account_number,counterpart_account_number,transaction_type,
               amount,balance_before,balance_after,transaction_date FROM transactions
    ), reconstructed AS (
        SELECT t.transaction_id,e.account_number,
               CASE WHEN e.account_number=t.account_number THEN t.counterpart_account_number ELSE t.account_number END,
               CASE WHEN t.transaction_type<>'TRANSFER' THEN t.transaction_type
                    WHEN e.account_number=t.account_number THEN 'TRANSFER_OUT' ELSE 'TRANSFER_IN' END,
               t.amount,e.balance_before,e.balance_after,e.entry_date
        FROM txn_sessions_005 t JOIN transaction_entries e ON e.transaction_id=t.transaction_id
    )
    SELECT (SELECT COUNT(*) FROM (SELECT * FROM original MINUS SELECT * FROM reconstructed))
         + (SELECT COUNT(*) FROM (SELECT * FROM reconstructed MINUS SELECT * FROM original))
    INTO differences FROM dual;
    IF differences > 0 THEN RAISE_APPLICATION_ERROR(-20003,'Account history differs'); END IF;
END;]';
        COMMIT;
    EXCEPTION WHEN OTHERS THEN
        ROLLBACK;
        EXECUTE IMMEDIATE 'ALTER TABLE transactions READ WRITE';
        RAISE;
    END;
    EXECUTE IMMEDIATE 'ALTER TABLE transactions RENAME TO transactions_pre_005';
    EXECUTE IMMEDIATE 'ALTER TABLE txn_sessions_005 RENAME TO transactions';
END;
/
