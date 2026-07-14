-- Oracle XE 21 (Docker) — IDEMPOTENT user setup on PDB: XEPDB1
-- Safe to re-run. Creates PRICE_EXPORT only if missing; always re-applies grants.
--
-- WHERE to run:
--   Database Client → XEPDB1 → SQL as SYSTEM (or DBA) — not SYS for day-to-day objects
--
-- After: Schemas → PRICE_EXPORT

-- === Run as SYSTEM (or CREATE USER privilege) on XEPDB1 ===

DECLARE
  v_count NUMBER;
BEGIN
  SELECT COUNT(*) INTO v_count
  FROM dba_users
  WHERE username = 'PRICE_EXPORT';

  IF v_count = 0 THEN
    EXECUTE IMMEDIATE q'[
      CREATE USER price_export IDENTIFIED BY "PriceExport1"
        DEFAULT TABLESPACE users
        TEMPORARY TABLESPACE temp
        QUOTA UNLIMITED ON users
    ]';
    DBMS_OUTPUT.PUT_LINE('Created user PRICE_EXPORT');
  ELSE
    DBMS_OUTPUT.PUT_LINE('User PRICE_EXPORT already exists — skipped CREATE USER');
  END IF;
END;
/

GRANT CREATE SESSION, CREATE TABLE, CREATE VIEW, CREATE SEQUENCE TO price_export;
GRANT CONNECT TO price_export;

-- Local learning password (change for anything beyond Docker POC):
--   User Id=price_export; Password=PriceExport1; Data Source=localhost:1521/XEPDB1
--
-- To reset password on re-run (optional, uncomment):
-- ALTER USER price_export IDENTIFIED BY "PriceExport1";
