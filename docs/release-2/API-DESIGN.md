# MTMS Release 2 — REST API Design

## 1. API Standards

- API project: MTMS.API
- Framework: ASP.NET Core Web API
- Target: .NET 10
- API version: v1
- Base URL (local): `https://localhost:7001/api/v1`
- Authentication: JWT Bearer
- Documentation: Swagger / OpenAPI
- Data format: JSON

The local port is provisional and will be confirmed during setup.

## 2. Authentication APIs

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `/auth/register` | Register a user |
| POST | `/auth/login` | Authenticate a user |
| POST | `/auth/refresh` | Refresh access token |
| POST | `/auth/logout` | Revoke refresh token |
| POST | `/auth/logout-all` | Revoke all user sessions |
| POST | `/auth/forgot-password` | Request password reset |
| POST | `/auth/reset-password` | Reset password |

## 3. Stations APIs

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/stations` | Get all stations |
| GET | `/stations/{id}` | Get station details |
| GET | `/stations/search?name={name}` | Search stations |

## 4. Metro Lines APIs

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/lines` | Get all metro lines |
| GET | `/lines/{id}` | Get line details |
| GET | `/lines/{id}/stations` | Get stations on a line |

## 5. Route APIs

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `/routes/calculate` | Calculate route between two stations |

Example request:

```json
{
  "sourceStationId": 1,
  "destinationStationId": 10
}
```

## 6. Fare APIs

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `/fares/calculate` | Calculate journey fare |

Example request:

```json
{
  "sourceStationId": 1,
  "destinationStationId": 10,
  "travelDate": "2026-12-26"
}
```

## 7. Token APIs

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `/tokens` | Issue a token |
| GET | `/tokens/{tokenNumber}` | Get token details |
| GET | `/tokens/my-tokens` | Get authenticated user's tokens |

## 8. Gate Validation APIs

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `/gates/validate-entry` | Validate token entry |
| POST | `/gates/validate-exit` | Validate token exit |

## 9. Security and Administration APIs

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/admin/users` | List users |
| GET | `/admin/audit-logs` | View audit logs |
| GET | `/security/login-history` | View login history |
| GET | `/security/sessions` | View active sessions |
| DELETE | `/security/sessions/{id}` | Revoke a session |

## 10. Standard HTTP Responses

| Status | Meaning |
|---|---|
| 200 | Successful request |
| 201 | Resource created |
| 204 | Successful request without response body |
| 400 | Invalid request |
| 401 | Authentication required |
| 403 | Access forbidden |
| 404 | Resource not found |
| 409 | Conflict |
| 429 | Too many requests |
| 500 | Internal server error |

## 11. API Security Rules

- Protected endpoints require JWT authentication.
- Admin endpoints require Admin authorization.
- Operator endpoints require appropriate role authorization.
- Validate every incoming request.
- Never expose passwords, OTPs or token secrets in API responses.
- Do not expose internal database entities.
- Apply rate limits to authentication endpoints.

## 12. Important Implementation Note

This document defines the proposed API contract.

Before implementing each endpoint, inspect the existing MTMS controllers, application services, entities and authorization rules.

Confirm actual request fields, response DTOs and permissions against the existing Release 1 implementation. Update this document if implementation decisions differ.