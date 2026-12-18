# Demo

## One-command startup

```bash
./scripts/demo.sh
```

Starts MongoDB, the API (`http://localhost:5000`, health at `/health/live`),
the Angular UI (`http://localhost:4200`), the demo PaymentApi
(`http://localhost:5001`), and the MockAgent (`http://localhost:5002`).
Demo seeding is idempotent — running it again does not duplicate data.
Stop with `docker compose down`.

## Demo credentials (demo-only)

| Username | Password | Role |
|---|---|---|
| `admin` | `password` | Admin (can approve investigations) |
| `investigator` | `password` | Investigator (creates investigations/probes) |
| `viewer` | `password` | Viewer |

These exist only for the local/hosted demo. They are not real authentication
and must never protect real data.

## Honesty note

Probe evidence in the demo is **simulated** (mock agent). Real runtime
instrumentation is tracked in issues #10-#13 and #18.
