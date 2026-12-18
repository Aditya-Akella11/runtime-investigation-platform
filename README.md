# Runtime Investigation Platform

A .NET-first, investigation-first platform for adding temporary, auditable
runtime probes to production systems without changing source code or deploying
a new version — collecting the runtime evidence existing telemetry does not
contain, then removing the instrumentation automatically.

This is not another observability, logging, or monitoring platform. It
complements tools like Datadog/Dynatrace/OpenTelemetry by creating missing
runtime evidence on demand. The intended technical moat is the runtime agent
and its safety system (redaction, bounded overhead, local limits, automatic
cleanup, audit), not the UI or API framework.

## Current state (honest, as of Sprint 9 + revive pass, Dec 2026)

**Built and working**
- ASP.NET Core modular monolith (Domain/Application/Infrastructure/API),
  Angular UI, MongoDB persistence, JWT auth, Docker Compose, CI.
- Investigation + probe lifecycle: create, template instantiation, approval
  workflow (Draft → PendingApproval → Active/Rejected), activate, evidence,
  deactivate/expire, audit trail.
- Advanced probe models: log, snapshot, metric, condition evaluation.
- Multi-tenancy + RBAC (Admin / Investigator / Viewer).
- Investigation templates with three built-in scenarios, idempotent demo seed,
  one-command demo startup (see `DEMO.md`).

**Simulated (labelled as such in API and UI)**
- Probe activation and evidence capture run through a mock agent
  (`MockAgentProbeDispatcher`, `demo/MockAgent`). Evidence carries
  `source: "simulated"` everywhere it is shown. This proves the workflow,
  not runtime instrumentation.

**Not built yet**
- The real runtime agent. `CorProfilerCallback` is a managed skeleton; nothing
  instruments another process. Tracked in issues #10–#13 (startup-hook agent,
  real probes, in-agent safety), #18 (native CLR profiler POC, gated on
  design-partner validation), #19–#20 (language-neutral protocol, Python agent).
- Kubernetes/Helm, analytics, self-service signup, billing — deferred until
  real instrumentation is proven.

## Run the demo

```bash
./scripts/demo.sh
```

UI at `http://localhost:4200`, API at `http://localhost:5000`.
Demo credentials and details: `DEMO.md`. Demo auth is a stub for the demo
only — never protect real data with it.

## Configuration

| Setting | How |
|---|---|
| JWT signing key | `Jwt__SigningKey` env var (required outside Development, ≥32 chars; known dev keys are rejected) |
| MongoDB | `MongoDb__ConnectionString` env var (required outside Development) |
| CORS origins | `Cors__AllowedOrigins__0`, `__1`, ... (default `http://localhost:4200`) |
| Demo seed | `Demo__Seed=true` (idempotent) |
| Frontend API URL | Runtime `frontend/public/config.js` (`window.__RIP_CONFIG__.apiBaseUrl`), falling back to the build-time default in `frontend/src/environments/environment.ts` |

No secrets are committed. Hosted-demo deployment: `documentation/HOSTED_DEMO.md`.

## Project structure

- `backend/` — ASP.NET Core API, application/domain/infrastructure, RuntimeAgent, tests
- `frontend/` — Angular client
- `demo/` — controlled demo apps (PaymentApi, MockAgent, SimpleApp)
- `documentation/` — vision, architecture, roadmap, sprint docs, audits
- `scripts/` — demo startup

## Documents

- `documentation/01_PRODUCT_VISION.md` — why this exists, wedge, principles
- `documentation/02_SYSTEM_ARCHITECTURE.md`
- `documentation/05_PROJECT_ROADMAP.md` — current phase and decision gates
- `documentation/REVIVE_AUDIT_2026-12-18.md` — verified baseline audit
- `DEMO.md` — demo startup and credentials
