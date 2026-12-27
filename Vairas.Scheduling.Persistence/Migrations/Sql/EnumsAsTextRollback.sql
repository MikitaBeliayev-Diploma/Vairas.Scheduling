-- Back to the 6 enum types with their labels in the original order. The checks that list the values go: the types
-- refuse any other value themselves. The 11 checks, the exclusion constraint, the foreign key of a lesson to its
-- series and the 5 defaults are created again over the enum types.

CREATE TYPE lesson_kind AS ENUM ('Practical', 'Theory');
CREATE TYPE lesson_status AS ENUM ('Cancelled', 'Completed', 'NoShow', 'Scheduled');
CREATE TYPE operation_status AS ENUM ('Committed', 'Pending', 'ReconciliationPending', 'Rejected');
CREATE TYPE recurrence_frequency AS ENUM ('Daily', 'Weekly');
CREATE TYPE request_status AS ENUM ('Confirmed', 'Draft', 'Infeasible', 'Ready', 'Rejected', 'Stale', 'Submitted', 'Superseded');
CREATE TYPE reservation_status AS ENUM ('Active', 'Released');

ALTER TABLE assessment_appointment
  DROP CONSTRAINT assessment_appointment_kind_known,
  DROP CONSTRAINT assessment_appointment_status_known;
ALTER TABLE candidate_lesson
  DROP CONSTRAINT candidate_lesson_kind_known;
ALTER TABLE lesson
  DROP CONSTRAINT lesson_kind_known,
  DROP CONSTRAINT lesson_status_known;
ALTER TABLE lesson_change
  DROP CONSTRAINT lesson_change_previous_status_known;
ALTER TABLE recurring_lesson_series
  DROP CONSTRAINT recurring_lesson_series_frequency_known,
  DROP CONSTRAINT recurring_lesson_series_kind_known;
ALTER TABLE reservation_claim
  DROP CONSTRAINT reservation_claim_status_known;
ALTER TABLE scheduling_operation
  DROP CONSTRAINT scheduling_operation_status_known;
ALTER TABLE scheduling_request
  DROP CONSTRAINT scheduling_request_status_known;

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
  ALTER COLUMN kind TYPE lesson_kind USING kind::lesson_kind,
  ALTER COLUMN status DROP DEFAULT,
  ALTER COLUMN status TYPE lesson_status USING status::lesson_status,
  ALTER COLUMN status SET DEFAULT 'Scheduled';
ALTER TABLE candidate_lesson
  ALTER COLUMN kind TYPE lesson_kind USING kind::lesson_kind;
ALTER TABLE lesson
  ALTER COLUMN kind TYPE lesson_kind USING kind::lesson_kind,
  ALTER COLUMN status DROP DEFAULT,
  ALTER COLUMN status TYPE lesson_status USING status::lesson_status,
  ALTER COLUMN status SET DEFAULT 'Scheduled';
ALTER TABLE lesson_change
  ALTER COLUMN previous_status TYPE lesson_status USING previous_status::lesson_status;
ALTER TABLE recurring_lesson_series
  ALTER COLUMN frequency TYPE recurrence_frequency USING frequency::recurrence_frequency,
  ALTER COLUMN kind TYPE lesson_kind USING kind::lesson_kind;
ALTER TABLE reservation_claim
  ALTER COLUMN status DROP DEFAULT,
  ALTER COLUMN status TYPE reservation_status USING status::reservation_status,
  ALTER COLUMN status SET DEFAULT 'Active';
ALTER TABLE scheduling_operation
  ALTER COLUMN status DROP DEFAULT,
  ALTER COLUMN status TYPE operation_status USING status::operation_status,
  ALTER COLUMN status SET DEFAULT 'Pending';
ALTER TABLE scheduling_request
  ALTER COLUMN status DROP DEFAULT,
  ALTER COLUMN status TYPE request_status USING status::request_status,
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
