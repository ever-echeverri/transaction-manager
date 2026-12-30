# H9 - English documentation and dash cleanup

**Area:** docs · frontend · backend
**Status:** Delivered - manual validation pending

## Scope

- Translate all project documentation to English: `docs/business/*`, `docs/technical/*`, `docs/board/*`, `AGENTS.md`, `frontend/README.md` (root `README.md` was already in English).
- Remove the em dash character (U+2014) and en dash character (U+2013) from all documentation and from frontend placeholders/labels, replacing them with plain hyphens or natural punctuation.
- Replace the frontend placeholder em dash with `-` and set the page title to `Transaction Manager`.
- No business rules, API contract, tests logic or UI behavior changed.

## Acceptance criteria

1. All documentation under `docs/` and project Markdown files are written in English.
2. Zero occurrences of em dash or en dash characters in tracked text files.
3. Frontend placeholders and paginator labels use plain `-`; `index.html` title is `Transaction Manager`.
4. Frontend tests and build stay green.

## Tasks

- **backend-dev:** translate `docs/business/01-transactions-and-anti-fraud-validation.md`, `docs/business/README.md`, `docs/technical/01-architecture-and-api.md` and `docs/technical/README.md`; remove em/en dashes.
- **frontend-dev:** translate `docs/board/README.md` and `H1`..`H8`; replace em/en dash placeholders in frontend source, tests and `index.html`; run `npm test` and `npm run build`.
- **lead:** translate `AGENTS.md`; clean em dashes in `README.md` and `frontend/README.md`; fix stale error-mapping note; update board.

## Findings

- User reported a `.azurewebsites.net` URL on their site (portfolio URL is `https://ever-echeverri.orvics.com/`). No occurrence of `azurewebsites.net` exists in TransactionManager tracked files, untracked sources or Git history (only inside a binary `Microsoft.AspNetCore.DataProtection.dll`); it must come from the portfolio or deployment repository, which is outside this active repository.
- Second sweep (30 Dec 2026): translated remaining comments in `frontend/src/styles.scss` and `docker-compose.yml`; removed legacy non-English patterns from `translateBackendMessage` in `http-error.util.ts`; renamed test search literals to English; renamed documentation paths and story files to English slugs (`docs/business/01-transactions-and-anti-fraud-validation.md`, `docs/technical/01-architecture-and-api.md`, `H1`..`H8`); updated every link in README, AGENTS, docs and board.
- Results: all docs in English, zero em/en dash matches in tracked files, no non-English text in docs, code, scripts, configs or tests; frontend 102/102 tests and build OK.
