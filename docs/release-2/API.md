# MTMS – REST API Reference

## 1. Overview

MTMS provides a versioned REST API for metro management, route calculation, fare processing, token operations, gate validation, and administration.

The API is implemented using ASP.NET Core Web API and shares application and infrastructure services with the MVC application.

## 2. Authentication

The API supports JWT-based authentication.

The authentication implementation includes:

- Access tokens
- Refresh tokens
- Refresh token rotation
- Refresh token hashing
- Refresh token family tracking
- Refresh token reuse detection
- Logout and token revocation

Protected endpoints require a valid access token and the appropriate authorization role.

## 3. API Modules

The API currently covers the following functional areas:

| Module | Purpose |
|---|---|
| Authentication | User authentication and token management |
| Stations | Station management |
| Metro Lines | Metro line management |
| Station-Line Mapping | Station and line associations |
| Station Routes | Route data management |
| Route Calculation | Route calculation |
| Fare Policies | Fare policy management |
| Fare Slabs | Fare slab management |
| Fare Rules | Fare rule management |
| Holiday Calendar | Holiday configuration |
| Fare Calculation | Fare calculation operations |
| Token Issuance | Token issuance |
| Token Management | Token management operations |
| Gate Validation | Token gate validation |
| Administration | Administrative operations |

## 4. Authorization

The API uses role-based authorization.

The main application roles are:

- **Admin**
- **Operator**

Access to administrative and management operations is restricted according to the configured authorization policies.

A valid JWT alone does not grant access to every endpoint; the caller must also satisfy the endpoint's authorization requirements.

## 5. API Versioning and Documentation

API versioning is configured in the API project.

Use the API's configured Swagger/OpenAPI documentation to inspect:

- Available endpoint paths
- HTTP methods
- Request parameters
- Request bodies
- Response schemas
- Authentication requirements
- API version information

This document describes functional modules rather than duplicating every generated endpoint definition.

## 6. Error Handling

API clients should handle standard HTTP response categories, including:

- `200 OK` – Successful request
- `201 Created` – Resource created
- `204 No Content` – Successful request with no response body
- `400 Bad Request` – Invalid request
- `401 Unauthorized` – Missing or invalid authentication
- `403 Forbidden` – Insufficient authorization
- `404 Not Found` – Resource not found
- `409 Conflict` – Conflicting operation
- `429 Too Many Requests` – Rate limit exceeded
- `500 Internal Server Error` – Unexpected server error

Actual response codes depend on the individual endpoint implementation.

## 7. API Testing

The implemented API modules were manually tested through Postman.

The complete Release 2 integration-test suite remains partially verified. Refer to [TESTING.md](TESTING.md) for the testing status.