-- Correct the six catalog IDs assigned by 006, preserving their relative order.
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
WHENEVER OSERROR EXIT FAILURE ROLLBACK
DECLARE
    total NUMBER;
    first_id NUMBER;
    last_id NUMBER;
    numeric_refs NUMBER;
    PROCEDURE restart_permission_sequence IS
        PRAGMA AUTONOMOUS_TRANSACTION;
    BEGIN
        -- Keep the parent's exclusive table lock across sequence DDL.
        EXECUTE IMMEDIATE 'ALTER SEQUENCE seq_permission_ids RESTART START WITH 7';
    END;
BEGIN
    LOCK TABLE permissions IN EXCLUSIVE MODE NOWAIT;
    SELECT COUNT(*), MIN(id), MAX(id) INTO total, first_id, last_id FROM permissions;
    IF total=6 AND first_id=21 AND last_id=26 THEN
        SELECT COUNT(*) INTO numeric_refs
        FROM all_constraints child
        JOIN user_cons_columns parent_col ON parent_col.constraint_name=child.r_constraint_name
        WHERE child.constraint_type='R' AND child.r_owner=USER
          AND parent_col.table_name='PERMISSIONS' AND parent_col.column_name='ID';
        IF numeric_refs>0 THEN
            RAISE_APPLICATION_ERROR(-20001,'Foreign key references PERMISSIONS.ID');
        END IF;
        UPDATE permissions SET id=id-20;
        restart_permission_sequence;
    END IF;
    COMMIT;
END;
/
