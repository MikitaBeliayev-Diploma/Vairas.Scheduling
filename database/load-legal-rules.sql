-- Imports a catalogue of mandatory scheduling rules (AC-011, AC-074). Run as the schema owner (migration role):
--
--   psql "$MIGRATION_DSN" -v ON_ERROR_STOP=1 -v catalogue="$(cat database/legal-rules/<catalogue>.json)" -f database/load-legal-rules.sql
--
-- A catalogue marked "synthetic": true is refused unless -v allow_synthetic=true is passed as well; use that only in
-- isolated Development or Testing. Re-running the same catalogue is a no-op; a changed rule needs a new revision.
\if :{?allow_synthetic}
\else
\set allow_synthetic false
\endif
BEGIN;
SELECT scheduling_import_legal_rules(:'catalogue'::jsonb, :'allow_synthetic'::boolean) AS rules_added;
COMMIT;
