# Roadmap

Research basis: education CRMs (HOLLIHOP: scheduling, finance, sales funnel, communications, analytics; Freshworks/Zoho/HubSpot education CRMs: early-warning on poor performance, automation, retention analytics).

## Done (iteration 1)
- Lead funnel: `New -> Contacted -> TrialScheduled -> Won(converted)/Lost(reason)`; conversion creates a Student atomically. API `/api/v1/leads`.
- Finance ledger rules (`Domain/Services/Ledger`) and debtors report `/api/v1/finance/debtors`.
- Deterministic risk scoring (`Domain/Services/StudentRisk`: absences 40, grades 30, debt 20, lateness 10) and `/api/v1/analytics/at-risk-students`.

## Next
1. Automation: daily `BackgroundService` that writes Notifications (+ outbox) for debtors, high-risk students, overdue lead follow-ups (`Lead.NextContactAt`).
2. gRPC: `Grpc.AspNetCore` notification stream + grpc-web for the portal; REST stays public.
3. Frontend: charts, Kanban for leads, command palette, risk widget on dashboard.
4. 3D/time (“4D”): branch/room 3D view and timeline of metrics; lazy-loaded with 2D fallback.
5. Observability: OpenTelemetry traces/metrics, Serilog sink.
6. Dependency hygiene: resolve NU1902/NU1903 advisories (Identity.Core, OpenApi) — currently warnings.
