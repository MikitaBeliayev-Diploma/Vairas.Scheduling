-- The 11 enum columns become text holding the same label, and the 6 enum types are dropped. The labels already
-- are the C# names of the values, so every column converts by a plain cast and no row is rewritten by hand.
--
-- PostgreSQL stores a check and the predicate of an exclusion constraint with the type of the column they compare,
-- so the 11 checks and the exclusion constraint that read such a column are dropped first and created again
-- afterwards with the same meaning. The foreign key from a lesson to its series includes the kind on both sides,
-- which must change together, so it is dropped and created again as well. A default is stored with a cast to the
-- enum type, so the 5 defaults are dropped and set again. An enum type refused any other value by itself; a text
-- column does not, so each of the 11 columns gets a check that lists its values. The trigger functions compare the
-- columns with plain literals and work with either type; privileges and row-level security policies stay.

ALTER TABLE assessment_appointment
  DROP CONSTRAINT assessment_type;
ALTER TABLE candidate_lesson
  DROP CONSTRAINT candidate_type;
ALTER TABLE lesson
  DROP CONSTRAINT "FK_lesson_recurring_lesson_series_series_id_school_id_kind",
  DROP CONSTRAINT lesson_completed_requires_actuals,
  DROP CONSTRAINT lesson_membership_basis,
  DROP CONSTRAINT lesson_type;
ALTER TABLE recurring_lesson_series
  DROP CONSTRAINT recurrence_weekdays;
ALTER TABLE reservation_claim
  DROP CONSTRAINT active_resource_no_overlap,
  DROP CONSTRAINT claim_release;
ALTER TABLE scheduling_operation
  DROP CONSTRAINT operation_finished;
ALTER TABLE scheduling_request
  DROP CONSTRAINT request_confirmed_metadata,
  DROP CONSTRAINT request_ready_metadata,
  DROP CONSTRAINT request_validated_metadata;

ALTER TABLE assessment_appointment
  ALTER COLUMN kind TYPE text USING kind::text,
  ALTER COLUMN status DROP DEFAULT,
  ALTER COLUMN status TYPE text USING status::text,
  ALTER COLUMN status SET DEFAULT 'Scheduled';
ALTER TABLE candidate_lesson
  ALTER COLUMN kind TYPE text USING kind::text;
ALTER TABLE lesson
  ALTER COLUMN kind TYPE text USING kind::text,
  ALTER COLUMN status DROP DEFAULT,
  ALTER COLUMN status TYPE text USING status::text,
  ALTER COLUMN status SET DEFAULT 'Scheduled';
ALTER TABLE lesson_change
  ALTER COLUMN previous_status TYPE text USING previous_status::text;
ALTER TABLE recurring_lesson_series
  ALTER COLUMN frequency TYPE text USING frequency::text,
  ALTER COLUMN kind TYPE text USING kind::text;
ALTER TABLE reservation_claim
  ALTER COLUMN status DROP DEFAULT,
  ALTER COLUMN status TYPE text USING status::text,
  ALTER COLUMN status SET DEFAULT 'Active';
ALTER TABLE scheduling_operation
  ALTER COLUMN status DROP DEFAULT,
  ALTER COLUMN status TYPE text USING status::text,
  ALTER COLUMN status SET DEFAULT 'Pending';
ALTER TABLE scheduling_request
  ALTER COLUMN status DROP DEFAULT,
  ALTER COLUMN status TYPE text USING status::text,
  ALTER COLUMN status SET DEFAULT 'Draft';

ALTER TABLE assessment_appointment
  ADD CONSTRAINT assessment_type CHECK ((kind = 'Practical' AND vehicle_id IS NOT NULL) OR (kind = 'Theory' AND vehicle_id IS NULL));
ALTER TABLE candidate_lesson
  ADD CONSTRAINT candidate_type CHECK ((kind = 'Practical' AND enrollment_id IS NOT NULL AND student_id IS NOT NULL AND vehicle_id IS NOT NULL AND group_id IS NULL) OR (kind = 'Theory' AND group_id IS NOT NULL AND enrollment_id IS NULL AND student_id IS NULL AND vehicle_id IS NULL));
ALTER TABLE lesson
  ADD CONSTRAINT "FK_lesson_recurring_lesson_series_series_id_school_id_kind" FOREIGN KEY (series_id, school_id, kind) REFERENCES recurring_lesson_series (id, school_id, kind) ON DELETE RESTRICT,
  ADD CONSTRAINT lesson_completed_requires_actuals CHECK (status <> 'Completed' OR (actual_start IS NOT NULL AND actual_end IS NOT NULL)),
  ADD CONSTRAINT lesson_membership_basis CHECK ((kind = 'Practical' AND group_membership_revision IS NULL) OR (kind = 'Theory' AND group_membership_revision IS NOT NULL AND group_membership_revision > 0)),
  ADD CONSTRAINT lesson_type CHECK ((kind = 'Practical' AND enrollment_id IS NOT NULL AND student_id IS NOT NULL AND vehicle_id IS NOT NULL AND group_id IS NULL) OR (kind = 'Theory' AND group_id IS NOT NULL AND enrollment_id IS NULL AND student_id IS NULL AND vehicle_id IS NULL));
ALTER TABLE recurring_lesson_series
  ADD CONSTRAINT recurrence_weekdays CHECK ((frequency = 'Daily' AND coalesce(cardinality(weekdays), 0) = 0) OR (frequency = 'Weekly' AND weekdays IS NOT NULL AND cardinality(weekdays) BETWEEN 1 AND 7 AND weekdays <@ ARRAY[1,2,3,4,5,6,7]::smallint[]));
ALTER TABLE reservation_claim
  ADD CONSTRAINT active_resource_no_overlap EXCLUDE USING gist (resource_kind WITH =, resource_key WITH =, tstzrange(starts_at, ends_at, '[)') WITH &&) WHERE (status = 'Active'),
  ADD CONSTRAINT claim_release CHECK ((status = 'Active' AND released_at IS NULL) OR (status = 'Released' AND released_at IS NOT NULL AND released_at >= created_at));
ALTER TABLE scheduling_operation
  ADD CONSTRAINT operation_finished CHECK ((status = 'Pending' AND finished_at IS NULL) OR status = 'ReconciliationPending' OR (status IN ('Committed', 'Rejected') AND finished_at IS NOT NULL));
ALTER TABLE scheduling_request
  ADD CONSTRAINT request_confirmed_metadata CHECK ((status = 'Confirmed' AND confirmed_at IS NOT NULL AND confirmed_operation_id IS NOT NULL) OR (status <> 'Confirmed' AND confirmed_at IS NULL AND confirmed_operation_id IS NULL)),
  ADD CONSTRAINT request_ready_metadata CHECK (status NOT IN ('Ready', 'Confirmed') OR generated_at IS NOT NULL),
  ADD CONSTRAINT request_validated_metadata CHECK (status NOT IN ('Submitted', 'Ready', 'Infeasible', 'Stale', 'Superseded', 'Confirmed') OR (submitted_at IS NOT NULL AND planning_start IS NOT NULL AND planning_end IS NOT NULL));

ALTER TABLE assessment_appointment
  ADD CONSTRAINT assessment_appointment_kind_known CHECK (kind IN ('Practical', 'Theory')),
  ADD CONSTRAINT assessment_appointment_status_known CHECK (status IN ('Cancelled', 'Completed', 'NoShow', 'Scheduled'));
ALTER TABLE candidate_lesson
  ADD CONSTRAINT candidate_lesson_kind_known CHECK (kind IN ('Practical', 'Theory'));
ALTER TABLE lesson
  ADD CONSTRAINT lesson_kind_known CHECK (kind IN ('Practical', 'Theory')),
  ADD CONSTRAINT lesson_status_known CHECK (status IN ('Cancelled', 'Completed', 'NoShow', 'Scheduled'));
ALTER TABLE lesson_change
  ADD CONSTRAINT lesson_change_previous_status_known CHECK (previous_status IN ('Cancelled', 'Completed', 'NoShow', 'Scheduled'));
ALTER TABLE recurring_lesson_series
  ADD CONSTRAINT recurring_lesson_series_frequency_known CHECK (frequency IN ('Daily', 'Weekly')),
  ADD CONSTRAINT recurring_lesson_series_kind_known CHECK (kind IN ('Practical', 'Theory'));
ALTER TABLE reservation_claim
  ADD CONSTRAINT reservation_claim_status_known CHECK (status IN ('Active', 'Released'));
ALTER TABLE scheduling_operation
  ADD CONSTRAINT scheduling_operation_status_known CHECK (status IN ('Committed', 'Pending', 'ReconciliationPending', 'Rejected'));
ALTER TABLE scheduling_request
  ADD CONSTRAINT scheduling_request_status_known CHECK (status IN ('Confirmed', 'Draft', 'Infeasible', 'Ready', 'Rejected', 'Stale', 'Submitted', 'Superseded'));

DROP TYPE lesson_kind;
DROP TYPE lesson_status;
DROP TYPE operation_status;
DROP TYPE recurrence_frequency;
DROP TYPE request_status;
DROP TYPE reservation_status;
