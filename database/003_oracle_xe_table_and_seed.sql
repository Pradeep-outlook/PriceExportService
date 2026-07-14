-- Oracle XE 21 — IDEMPOTENT table + seed (simulates production VIEW columns)
-- Safe to re-run: creates table/index if missing; seed rows upserted by (fill_stn_id, pos_srl).
--
-- WHERE to run:
--   XEPDB1 → connect as PRICE_EXPORT → New Query
--
-- Unquoted names → UPPERCASE (FILL_STN_ID, …). Dapper maps case-insensitively.

-- === Run as PRICE_EXPORT on XEPDB1 ===

-- Table
DECLARE
  v_count NUMBER;
BEGIN
  SELECT COUNT(*) INTO v_count
  FROM user_tables
  WHERE table_name = 'PRICE_EXPORT_ROWS';

  IF v_count = 0 THEN
    EXECUTE IMMEDIATE q'[
      CREATE TABLE price_export_rows (
          fill_stn_id    VARCHAR2(50)    NOT NULL,
          fill_stn_name  VARCHAR2(200),
          pos_srl        VARCHAR2(50),
          pos_descr      VARCHAR2(500),
          stock_units    NUMBER(18,3),
          bar_code       VARCHAR2(100),
          plu_price      NUMBER(18,4)
      )
    ]';
    DBMS_OUTPUT.PUT_LINE('Created table PRICE_EXPORT_ROWS');
  ELSE
    DBMS_OUTPUT.PUT_LINE('Table PRICE_EXPORT_ROWS already exists — skipped');
  END IF;
END;
/

-- Index (per-site filter)
DECLARE
  v_count NUMBER;
BEGIN
  SELECT COUNT(*) INTO v_count
  FROM user_indexes
  WHERE index_name = 'IX_PRICE_EXPORT_ROWS_SITE';

  IF v_count = 0 THEN
    EXECUTE IMMEDIATE
      'CREATE INDEX ix_price_export_rows_site ON price_export_rows (fill_stn_id)';
    DBMS_OUTPUT.PUT_LINE('Created index IX_PRICE_EXPORT_ROWS_SITE');
  ELSE
    DBMS_OUTPUT.PUT_LINE('Index IX_PRICE_EXPORT_ROWS_SITE already exists — skipped');
  END IF;
END;
/

-- Unique key for idempotent seed (site + pos serial)
DECLARE
  v_count NUMBER;
BEGIN
  SELECT COUNT(*) INTO v_count
  FROM user_constraints
  WHERE constraint_name = 'UK_PRICE_EXPORT_ROWS_SITE_POS'
    AND table_name = 'PRICE_EXPORT_ROWS';

  IF v_count = 0 THEN
    EXECUTE IMMEDIATE q'[
      ALTER TABLE price_export_rows
        ADD CONSTRAINT uk_price_export_rows_site_pos
        UNIQUE (fill_stn_id, pos_srl)
    ]';
    DBMS_OUTPUT.PUT_LINE('Added UNIQUE (fill_stn_id, pos_srl)');
  ELSE
    DBMS_OUTPUT.PUT_LINE('Unique constraint already exists — skipped');
  END IF;
END;
/

-- Seed: MERGE so re-run updates values instead of duplicating
MERGE INTO price_export_rows t
USING (
  SELECT 'SITE001' AS fill_stn_id, 'Downtown Station' AS fill_stn_name,
         '1001' AS pos_srl, 'Bottled Water 500ml' AS pos_descr,
         120 AS stock_units, '6281000000011' AS bar_code, 1.5000 AS plu_price FROM dual
  UNION ALL
  SELECT 'SITE001', 'Downtown Station', '1002', 'Energy Drink 250ml', 45, '6281000000028', 3.2500 FROM dual
  UNION ALL
  SELECT 'SITE001', 'Downtown Station', '1003', 'Chocolate Bar', 80, '6281000000035', 2.0000 FROM dual
  UNION ALL
  SELECT 'SITE002', 'Airport Station', '2001', 'Bottled Water 500ml', 200, '6281000000011', 1.7500 FROM dual
  UNION ALL
  SELECT 'SITE002', 'Airport Station', '2002', 'Coffee Cup', 60, '6281000000042', 8.0000 FROM dual
) s
ON (t.fill_stn_id = s.fill_stn_id AND t.pos_srl = s.pos_srl)
WHEN MATCHED THEN UPDATE SET
  t.fill_stn_name = s.fill_stn_name,
  t.pos_descr     = s.pos_descr,
  t.stock_units   = s.stock_units,
  t.bar_code      = s.bar_code,
  t.plu_price     = s.plu_price
WHEN NOT MATCHED THEN INSERT (
  fill_stn_id, fill_stn_name, pos_srl, pos_descr, stock_units, bar_code, plu_price
) VALUES (
  s.fill_stn_id, s.fill_stn_name, s.pos_srl, s.pos_descr, s.stock_units, s.bar_code, s.plu_price
);

COMMIT;

-- Smoke-check:
--   SELECT COUNT(*) FROM price_export_rows;              -- expect 5
--   SELECT * FROM price_export_rows WHERE fill_stn_id = 'SITE001';  -- expect 3
--
-- Dapper later:
--   SELECT ... FROM price_export_rows WHERE fill_stn_id = :siteId
-- Phase 6: swap table for real VIEW name.
