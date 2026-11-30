-- AC-011 / AC-074: mandatory rules are delivered as a versioned catalogue with their source, applicability and the
-- validation decision. The owner of the schema imports a catalogue; the runtime role can only read the result.
CREATE FUNCTION scheduling_import_legal_rules(catalogue jsonb, allow_synthetic boolean DEFAULT false)
RETURNS integer LANGUAGE plpgsql SET search_path = pg_catalog, public, pg_temp AS $$
DECLARE item jsonb; prior scheduling_rule_version; added integer := 0; decided_by uuid; decided_at timestamptz;
  v_rule uuid; v_revision integer; v_code text; v_category text; v_limit numeric(12,3); v_unit text; v_from timestamptz; v_to timestamptz; v_source text;
BEGIN
  IF jsonb_typeof(catalogue) IS DISTINCT FROM 'object' OR jsonb_typeof(catalogue->'rules') IS DISTINCT FROM 'array'
     OR coalesce(btrim(catalogue->>'catalogueId'), '') = '' OR jsonb_typeof(catalogue->'synthetic') IS DISTINCT FROM 'boolean' THEN
    RAISE EXCEPTION 'legal catalogue shape: catalogueId, synthetic and rules are required';
  END IF;
  IF (catalogue->>'synthetic')::boolean AND NOT allow_synthetic THEN
    RAISE EXCEPTION 'synthetic legal catalogue refused: it is not a verified legal source';
  END IF;
  decided_by := (catalogue->'verification'->>'decidedByUserId')::uuid;
  decided_at := (catalogue->'verification'->>'decidedAt')::timestamptz;
  IF decided_by IS NULL OR decided_at IS NULL OR coalesce(btrim(catalogue->'verification'->>'decision'), '') <> 'Verified' THEN
    RAISE EXCEPTION 'legal catalogue requires a recorded Verified decision with its actor and time';
  END IF;
  FOR item IN SELECT value FROM jsonb_array_elements(catalogue->'rules') LOOP
    v_rule := (item->>'ruleId')::uuid; v_revision := (item->>'revision')::integer; v_code := item->>'ruleCode';
    v_category := nullif(item->>'categoryCode', ''); v_limit := (item->>'numericLimit')::numeric(12,3); v_unit := nullif(item->>'unit', '');
    v_from := (item->>'effectiveFrom')::timestamptz; v_to := (item->>'effectiveTo')::timestamptz; v_source := btrim(coalesce(item->>'sourceReference', ''));
    IF v_rule IS NULL OR v_revision IS NULL OR v_from IS NULL OR v_source = '' OR v_code NOT IN ('LEGAL_TRAINING_HOUR_MINUTES','LEGAL_MAX_PRACTICAL_MINUTES_PER_DAY',
       'LEGAL_MAX_THEORY_MINUTES_PER_DAY','LEGAL_MINIMUM_BREAK_MINUTES','LEGAL_PRACTICAL_INDIVIDUAL','LEGAL_INSTRUCTOR_ELIGIBILITY','LEGAL_CATEGORY_ELIGIBILITY') THEN
      RAISE EXCEPTION 'legal rule shape: %', item;
    END IF;
    SELECT * INTO prior FROM scheduling_rule_version WHERE rule_id = v_rule AND revision = v_revision;
    IF FOUND THEN
      -- A published revision is immutable: the same catalogue may be imported again, a different one needs a new revision.
      IF prior.source_kind <> 'Legal' OR prior.rule_code <> v_code OR prior.category_code IS DISTINCT FROM v_category OR prior.numeric_limit IS DISTINCT FROM v_limit
         OR prior.unit IS DISTINCT FROM v_unit OR prior.effective_from <> v_from OR prior.effective_to IS DISTINCT FROM v_to OR prior.source_reference <> v_source THEN
        RAISE EXCEPTION 'legal rule % revision % is already published with different content', v_rule, v_revision;
      END IF;
      CONTINUE;
    END IF;
    IF v_revision <> coalesce((SELECT max(revision) FROM scheduling_rule_version WHERE rule_id = v_rule), 0) + 1 THEN
      RAISE EXCEPTION 'legal rule % revision % does not follow the published history', v_rule, v_revision;
    END IF;
    IF EXISTS(SELECT 1 FROM scheduling_rule_version WHERE rule_id = v_rule AND (source_kind <> 'Legal' OR rule_code <> v_code)) THEN
      RAISE EXCEPTION 'rule % belongs to another rule', v_rule;
    END IF;
    INSERT INTO scheduling_rule_version(id, rule_id, revision, source_kind, school_id, category_code, rule_code, severity, override_policy, scope_kind,
      decision_reason, numeric_limit, unit, effective_from, effective_to, source_reference, verification_status, decided_at, created_by_user_id, created_at, decided_by_user_id)
    VALUES (gen_random_uuid(), v_rule, v_revision, 'Legal', NULL, v_category, v_code, 'Hard', 'Locked', 'School',
      left('Catalogue ' || btrim(catalogue->>'catalogueId'), 500), v_limit, v_unit, v_from, v_to, v_source, 'Verified', decided_at, decided_by, clock_timestamp(), decided_by);
    added := added + 1;
  END LOOP;
  -- Proposals computed under the previous mandatory rules must be generated again.
  IF added > 0 THEN UPDATE scheduling_request SET status = 'Stale' WHERE status = 'Ready'; END IF;
  RETURN added;
END $$;
REVOKE ALL ON FUNCTION scheduling_import_legal_rules(jsonb, boolean) FROM PUBLIC;
