# Catalogue of mandatory scheduling rules

Scheduling refuses to plan or book while a mandatory rule is missing or unverified (`RULE_VERIFICATION_REQUIRED`).
Mandatory rules are not typed in by a school: the operator imports a **catalogue** — a JSON file that names the legal
source of every rule, the date it applies from and the recorded verification decision (BA AC-011, AC-074, section 2.8).

## Format

| Field | Meaning |
|---|---|
| `catalogueId` | Stable name of this catalogue edition; stored with every imported rule version |
| `synthetic` | `true` for demonstration values. A synthetic catalogue is refused unless the operator passes `allow_synthetic=true` |
| `jurisdiction`, `description` | Free text for the reader |
| `verification.decision` | Must be `Verified` |
| `verification.decidedByUserId`, `verification.decidedAt` | Who verified the catalogue against the source, and when |
| `rules[].ruleId` | Stable identity of one rule across its revisions |
| `rules[].revision` | 1, 2, 3 … — must continue the published history without gaps |
| `rules[].ruleCode` | One of the seven `LEGAL_*` codes in `Vairas.Scheduling.Domain/Rules/RuleCodes.cs` |
| `rules[].categoryCode` | Licence category the rule applies to, or `null` for all categories |
| `rules[].numericLimit`, `rules[].unit` | The limit and its unit (`Minutes`), or both `null` for a yes/no rule |
| `rules[].effectiveFrom`, `rules[].effectiveTo` | Period of validity (UTC); `effectiveTo` may be `null` |
| `rules[].sourceReference` | Citation of the legal act, article and edition |

## Importing

```
psql "$MIGRATION_DSN" -v ON_ERROR_STOP=1 -v catalogue="$(cat database/legal-rules/<catalogue>.json)" -f database/load-legal-rules.sql
```

The import runs as the schema owner; the service account can read mandatory rules but cannot add or change them.

- Importing the same catalogue again adds nothing.
- A published revision is immutable. To change a value, add the rule again with the next `revision` and its own
  `effectiveFrom`; the earlier revision stays in the history.
- When new rules are added, proposals that were ready for confirmation become `Stale` and must be generated again.

## `synthetic-demo.json`

Demonstration values for the local stack and tests (45-minute training hour, 135 and 180 minutes per day, 15-minute
break). They are **not** a statement of Lithuanian law. Before a real school uses the system, a competent person must
prepare a catalogue from the legal acts in force, record the verification decision in it, and import it with
`"synthetic": false`.
