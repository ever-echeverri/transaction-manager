# 01 - Transactions and anti-fraud validation

## Problem

TransactionManager records money movements between accounts and decides, before considering them approved, whether they represent a fraud risk. Validation does not happen in the same request that records the transaction: it is processed afterwards, asynchronously, so that recording does not depend on the availability of the validator.

## Actors

- **Operator or source system**: records a transaction indicating the source account, target account, transfer type and amount.
- **Anti-fraud validator**: evaluates each recorded transaction against the individual amount and daily accumulated amount rules.
- **Reviewer**: reviews the transaction list, the detail of a transaction and the summary by status.

The product is a demonstration application: it has no authentication, roles or separation by companies.

## Flow

1. A transaction is recorded. It starts in **Pending** status with the date and time of the moment of recording in UTC.
2. The anti-fraud validator consumes the recorded transaction and applies the rules.
3. The result is stored in **Approved** or **Rejected** status with its reason. The transaction status is updated to reflect it.
4. If the validation is received more than once for the same transaction, it is ignored without evaluating or notifying again.

## Business rules

### Recording

- The source account and the target account are mandatory identifiers and cannot be empty.
- The amount must be greater than zero.
- The transfer type is one of: **Internal** or **External**.
- A valid transaction always starts as **Pending**; the initial status cannot be chosen.

### Anti-fraud validation

The limits depend on the transfer type and are inclusive:

| Type | Limit per transaction | Daily UTC limit (same source account + type) |
|---|---|---|
| **Internal** | `2000` | `20000` |
| **External** | `1000` | `10000` |

- **Individual limit**: if the amount exceeds the limit for the type, it is rejected with the reason `Transaction amount cannot exceed: <limit>` (`2000` for internal, `1000` for external).
- **Daily limit**: if the sum of the amounts already evaluated for the same source account and the same type during the current UTC day, plus the new amount, exceeds the daily limit for the type, it is rejected with the reason `Total transactions for the day cannot exceed <limit>` (`20000` for internal, `10000` for external).
- If both limits are breached, it is rejected once and the reasons are joined with `, ` in that order: first the individual limit and then the daily limit.
- The exact limit values are considered valid; they are exceeded only with strictly greater values.
- The result is stored with **Approved** or **Rejected** status, the evaluated type, the reason when applicable and the occurrence and evaluation dates.
- If an evaluation already exists for the same transaction, another one is not created and the result is not notified again.

### Status update

- When the validation result is received, the transaction status is updated.
- If the transaction was rejected, the reason is kept. If it was approved, no rejection reason remains.
- If the transaction does not exist, the error is logged and the process continues with the next result.

## Value

- Recording transactions responds without waiting for the anti-fraud decision.
- The rejection rules are explicit, reproducible and auditable through the stored reason.
- Retrying a repeated message does not duplicate evaluations or results.

## Limits

- Validation is performed against the current UTC date, not against the user's time zone.
- The daily limit is calculated over the evaluations already stored for the same source account and the same transfer type; each type has its own daily allowance. There are no accounts as their own entities.
- There are no alerts, account blocking or manual review flows: only approved or rejected.
- There is no editing or deletion of transactions; only recording, detail query, list, summary and status update as a consequence of the validation.
