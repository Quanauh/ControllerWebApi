-- Upgrade HUANBANK after migrations 001 and 002. Run with F5 or SQL*Plus.
-- Pause writers and back up the five affected tables first: Oracle DDL commits.
-- Existing rows are updated in place. Each phase can resume after interruption.
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
WHENEVER OSERROR EXIT FAILURE ROLLBACK

DECLARE
    FUNCTION has_column(t VARCHAR2, col VARCHAR2) RETURN BOOLEAN IS
        n NUMBER;
    BEGIN
        SELECT COUNT(*) INTO n FROM user_tab_columns WHERE table_name=t AND column_name=col;
        RETURN n=1;
    END;

    FUNCTION key_name(t VARCHAR2, kind VARCHAR2, cols VARCHAR2) RETURN VARCHAR2 IS
        result VARCHAR2(128);
    BEGIN
        SELECT MAX(constraint_name) INTO result FROM (
            SELECT c.constraint_name FROM user_constraints c
            JOIN user_cons_columns cc ON cc.constraint_name=c.constraint_name
            WHERE c.table_name=t AND c.constraint_type=kind
            GROUP BY c.constraint_name
            HAVING LISTAGG(cc.column_name, ',') WITHIN GROUP (ORDER BY cc.position)=cols
        );
        RETURN result;
    END;

    PROCEDURE drop_key(t VARCHAR2, kind VARCHAR2, cols VARCHAR2) IS
        k VARCHAR2(128) := key_name(t,kind,cols);
    BEGIN
        IF k IS NOT NULL THEN
            EXECUTE IMMEDIATE 'ALTER TABLE '||t||' DROP CONSTRAINT '||DBMS_ASSERT.ENQUOTE_NAME(k,FALSE);
        END IF;
    END;

    PROCEDURE drop_column_if_present(t VARCHAR2, col VARCHAR2) IS
    BEGIN
        IF has_column(t,col) THEN
            EXECUTE IMMEDIATE 'ALTER TABLE '||t||' DROP COLUMN '||col;
        END IF;
    END;

    -- The previous role/rule migration can leave an index and constraint with different names.
    PROCEDURE promote_pk(t VARCHAR2, cols VARCHAR2, pk VARCHAR2) IS
        uq VARCHAR2(128) := key_name(t,'U',cols);
        ix VARCHAR2(128);
        using_ix VARCHAR2(200);
    BEGIN
        IF key_name(t,'P',cols) IS NOT NULL THEN RETURN; END IF;
        IF uq IS NOT NULL THEN
            SELECT index_name INTO ix FROM user_constraints WHERE constraint_name=uq;
            EXECUTE IMMEDIATE 'ALTER TABLE '||t||' DROP CONSTRAINT '||
                DBMS_ASSERT.ENQUOTE_NAME(uq,FALSE)||' KEEP INDEX';
            using_ix := ' USING INDEX '||DBMS_ASSERT.ENQUOTE_NAME(ix,FALSE);
        END IF;
        drop_key(t,'P','ID');
        EXECUTE IMMEDIATE 'ALTER TABLE '||t||' ADD CONSTRAINT '||pk||
            ' PRIMARY KEY ('||cols||')'||using_ix;
    END;

    PROCEDURE copy_code(t VARCHAR2, old_fk VARCHAR2, parent_table VARCHAR2, code VARCHAR2) IS
        bad NUMBER;
        nullable_flag VARCHAR2(1);
        width NUMBER;
        units VARCHAR2(4);
    BEGIN
        IF NOT has_column(t,old_fk) THEN
            IF NOT has_column(t,code) THEN
                RAISE_APPLICATION_ERROR(-20001,'Missing source and target on '||t);
            END IF;
            RETURN;
        END IF;
        IF NOT has_column(t,code) THEN
            SELECT char_length, CASE char_used WHEN 'C' THEN 'CHAR' ELSE 'BYTE' END
            INTO width, units FROM user_tab_columns
            WHERE table_name=parent_table AND column_name=code AND data_type='VARCHAR2';
            EXECUTE IMMEDIATE 'ALTER TABLE '||t||' ADD ('||code||' VARCHAR2('||width||' '||units||'))';
        END IF;
        EXECUTE IMMEDIATE 'UPDATE '||t||' x SET '||code||'=(SELECT p.'||code||
            ' FROM '||parent_table||' p WHERE p.ID=x.'||old_fk||') WHERE x.'||code||' IS NULL';
        EXECUTE IMMEDIATE 'SELECT COUNT(*) FROM '||t||' x WHERE NOT EXISTS (SELECT 1 FROM '||
            parent_table||' p WHERE p.ID=x.'||old_fk||' AND p.'||code||'=x.'||code||')' INTO bad;
        IF bad<>0 THEN RAISE_APPLICATION_ERROR(-20002,'Unmatched or inconsistent codes on '||t); END IF;
        SELECT nullable INTO nullable_flag FROM user_tab_columns WHERE table_name=t AND column_name=code;
        IF nullable_flag='Y' THEN EXECUTE IMMEDIATE 'ALTER TABLE '||t||' MODIFY ('||code||' NOT NULL)'; END IF;
    END;

    PROCEDURE convert_config(t VARCHAR2, old_fk VARCHAR2, parent_table VARCHAR2, code VARCHAR2,
                             parent_pk VARCHAR2, link_pk VARCHAR2, link_fk VARCHAR2) IS
    BEGIN
        drop_key(t,'R',old_fk);
        promote_pk(parent_table,code,parent_pk);
        IF key_name(t,'R',code) IS NULL THEN
            EXECUTE IMMEDIATE 'ALTER TABLE '||t||' ADD CONSTRAINT '||link_fk||
                ' FOREIGN KEY ('||code||') REFERENCES '||parent_table||' ('||code||')';
        END IF;
        promote_pk(t,'ROLE_ID,'||code,link_pk);
        drop_key(t,'U','ROLE_ID,'||old_fk);
        drop_column_if_present(t,old_fk);
        drop_column_if_present(t,'ID');
        drop_column_if_present(parent_table,'ID');
    END;
BEGIN
    copy_code('ROLE_PERMISSIONS','PERMISSION_ID','PERMISSIONS','PERMISSION_CODE');
    copy_code('ROLE_ABAC_RULES','RULE_ID','ABAC_RULES','RULE_CODE');

    promote_pk('ACCOUNT_ROLES','ACCOUNT_ID,ROLE_ID','PK_ACCOUNT_ROLES');
    drop_column_if_present('ACCOUNT_ROLES','ID');
    convert_config('ROLE_PERMISSIONS','PERMISSION_ID','PERMISSIONS','PERMISSION_CODE',
                   'PK_PERMISSIONS_CODE','PK_ROLE_PERMISSIONS','FK_RP_PERMISSION_CODE');
    convert_config('ROLE_ABAC_RULES','RULE_ID','ABAC_RULES','RULE_CODE',
                   'PK_ABAC_RULE_CODE','PK_RAR_ROLE_CODE','FK_RAR_RULE_CODE');
END;
/
