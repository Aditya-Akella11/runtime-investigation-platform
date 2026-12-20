# Revive Audit — 2026-12-18 (Issue #1)

Baseline: `main` at `14c087a` (Sprint 9 merge, 2026-09-16). Repo parked since then.

## Verified results

| Check | Result |
|---|---|
| Backend build (`.NET SDK 8.0.428`) | **Build succeeds, 0 warnings/errors.** Test execution could not complete in the audit VM: vstest testhost connections are intercepted by the VM egress proxy (`vstest.console process failed to connect to testhost`), so the Sprint 9 claim of 177 passing tests is **not locally verified** — CI on this PR is the verification. CI currently triggers only on PRs to `main`, so stacked PRs targeting feature branches do not run CI; widening `.github/workflows/ci.yml` to `feature/**` bases requires the GitHub App `workflows` permission (403 in this pass) or an owner edit |
| Frontend `npm ci` + `ng build` (Node 24) | **Build succeeds**; initial bundle 290.50 kB raw / 81.80 kB estimated transfer |
| Docker Compose | **Not run** — no Docker in the audit environment. Static review below; services were exercised via the test suite (`WebApplicationFactory`) instead |

## Compose static-review findings (blockers for the demo, fixed in later issues)

1. **No CORS configured in the API.** The Angular UI on `:4200` calling the API on
   `:5000` is cross-origin; browsers will block it. (Fixed with the demo/hosted work.)
2. **Frontend service runs the Angular dev server** (`npm install && npm run start`)
   with the source tree volume-mounted — slow, non-reproducible, not a production image.
3. **API runs as `Development`** with the committed development JWT signing key
   (`SuperSecretDevelopmentSigningKey123!` in both appsettings files). Issue #2.
4. **Hard-coded `http://localhost:5000/api`** in Angular services/components.
   Issue #3.
5. **Demo target apps are not in compose.** `demo/PaymentApi` (:5001) and
   `demo/MockAgent` (:5002) have Dockerfiles but no compose services, so the
   one-command demo cannot show the full loop. Issue #4.
6. Healthchecks exist for API (`/health/live`) and MongoDB; frontend has none.
7. Template seeding runs fire-and-forget at startup and swallows failures;
   there is no tenant/user/application demo seed. Issue #4.

## Honest state of instrumentation

Probe activation is in-process/simulated (`MockAgentProbeDispatcher`,
`demo/MockAgent`, RuntimeAgent `/simulate`). `CorProfilerCallback` is a managed
skeleton. Nothing instruments another process yet — that is issues #10–#13/#18,
not this revive pass. Simulated evidence must be labelled as simulated (#6).

## Changes in this issue

- Removed placeholder files: `Class1.cs` (Domain/Application/Infrastructure)
  and `UnitTest1.cs` (all four test projects). The four placeholder tests are
  gone, so the backend total drops from 177 to 173 real tests.
- This audit document.

## Out-of-scope findings logged for later issues

- `AuthController.ValidateUser` accepts any username with password `password`
  and trusts client-supplied tenant/role — demo stub, must not reach a hosted
  demo unchanged in spirit; demo credentials must be clearly demo-only (#4/#9),
  real auth is future work.
- Audit trail is in-memory only (`DemoWorkflowStore`); investigation/probe
  lifecycle transitions outside the demo workflow are not audited yet (#5).
- `ProbesController.GetResults`/evidence ingestion/snapshot/metrics endpoints
  have no `[Authorize]` (#17 tenant/RBAC audit).
