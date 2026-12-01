# Architecture

Omuz starts as a modular monolith. `Domain` owns entities and invariants; `Application` owns CQRS use cases, DTOs and abstractions; `Infrastructure` owns Identity, PostgreSQL, token rotation, migrations and integrations; `Api` is the composition root and HTTP boundary.

All protected data is filtered by branch in the API. UI menu visibility is only a convenience and never an authorization boundary. Access tokens remain in process memory; refresh tokens use an HttpOnly cookie. Refresh reuse revokes the complete token family.

Critical operations—student transfer, token rotation and financial posting—are transactional. Business writes generate immutable audit records. Files are allow-listed, renamed randomly, stored outside web root and downloaded through an authorized endpoint.

The three clients share the dark design tokens but remain independently deployable. The gateway exposes the React portal on port 80, Admin on 5001 and Manager on 5002.
