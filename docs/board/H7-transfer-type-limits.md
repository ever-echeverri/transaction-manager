# H7 - Anti-fraud limits by transfer type (Internal/External)

**Status:** Delivered - manual validation pending from the user
**Area:** backend · frontend · documentation
**Origin:** the transfer type did not affect the validation; the user defined keeping only two types with different limits and documenting it.

## Implemented rules

| Type | Limit per transaction | Daily UTC limit (same source account + type) |
|---|---|---|
| `Internal` | `2000` | `20000` |
| `External` | `1000` | `10000` |

- `Payment` is removed; only `Internal` and `External` exist (values 1 and 2).
- The daily accumulated is calculated by source account + type and UTC date.
- Reasons: `Transaction amount cannot exceed: <limit>` and `Total transactions for the day cannot exceed <limit>`; if both apply they are joined with `, ` in that order. Exact limits are valid.
- `FraudAssessment` persists `TransferType` (new column and index) to separate the daily accumulated by type.

## Criteria

- [x] Rules by type in `AntiFraudRuleService` and handler with tests for internal and external (exact limits, individual, daily, both reasons).
- [x] Incremental migration `AddTransferTypeToFraudAssessments` in AntiFraudService.
- [x] Repository and tests for separating accumulated amounts by type; validators updated (`Internal` or `External`).
- [x] Frontend without `Payment`, form help with limits by type, tests updated.
- [x] README, AGENTS, business/technical docs updated.
- [x] Build and suites: TransactionService 46/46, AntiFraud.Worker 33/33, frontend 46/46.

## Findings and pending items

- Pending manual validation: worker migration on startup, `Internal`/`External` creation and rejections with limits 1000/10000 and 2000/20000.
