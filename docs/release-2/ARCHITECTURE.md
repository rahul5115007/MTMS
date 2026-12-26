# MTMS Release 2 — System Architecture

## 1. Architecture Overview

MTMS Release 2 will retain the existing layered architecture and introduce a separate REST API project.

The application will remain a modular monolith. Microservices are not part of this release.

## 2. Solution Structure

```text
MTMS
│
├── src
│   ├── MTMS.web
│   │   └── Existing ASP.NET Core MVC application
│   │
│   ├── MTMS.API
│   │   └── New ASP.NET Core Web API
│   │
│   ├── MTMS.Application
│   │   └── Business use cases and services
│   │
│   ├── MTMS.Domain
│   │   └── Entities and business rules
│   │
│   └── MTMS.Infrastructure
│       └── EF Core, SQL Server, Identity and external integrations
│
├── tests
│   ├── MTMS.UnitTests
│   ├── MTMS.IntegrationTests
│   └── MTMS.E2ETests
│
└── docs
    └── release-2
```

This is the proposed structure. We will inspect the existing solution before creating or moving projects.

## 3. High-Level Architecture

```text
                 Users / Clients
                        |
             -----------------------
             |                     |
         MVC Website           Mobile Clients
             |                     |
          MTMS.web              MTMS.API
             |                     |
             -----------------------
                        |
                Application Layer
                        |
                   Domain Layer
                        |
               Infrastructure Layer
                        |
                  SQL Server
```

The MVC website and API will reuse the same application services and business rules.

## 4. Project Responsibilities

### MTMS.web
- Existing MVC user interface.
- Admin and Operator dashboards.
- Existing web workflows.
- Existing Identity-based website authentication.

### MTMS.API
- REST API endpoints.
- JWT authentication.
- Request and response DTOs.
- API validation and error responses.
- API versioning.
- OpenAPI documentation.

### MTMS.Application
- Fare calculation.
- Route calculation.
- Token issuance and management.
- Gate validation.
- Station and metro line operations.
- Authentication-related application use cases.

### MTMS.Domain
- Domain entities.
- Business rules.
- Domain-level validations.

### MTMS.Infrastructure
- SQL Server and EF Core.
- Identity implementation.
- Repositories and persistence.
- Email and SMS provider integrations.
- External authentication integrations.

## 5. Authentication Architecture

### Website authentication
The existing MVC website will retain its existing cookie-based Identity authentication.

### API authentication
The API will use:
- JWT access tokens.
- Secure refresh tokens.
- Refresh token rotation.
- Token revocation.
- Admin and Operator role authorization.

### Additional authentication methods
Planned enhancements:
- Email OTP.
- SMS OTP.
- Google OAuth.
- TOTP authenticator applications.
- Recovery codes.

Authentication methods will be introduced incrementally.

## 6. API Design Standards

- Base path: `/api/v1/`
- Use HTTP methods according to REST conventions.
- Use DTOs rather than exposing EF Core entities.
- Use appropriate HTTP status codes.
- Use centralized exception handling.
- Return consistent ProblemDetails errors.
- Validate request data.
- Document endpoints through OpenAPI.

## 7. Database Architecture

The existing SQL Server database will remain the main application database.

Database changes will be introduced through controlled EF Core migrations.

Testing databases must remain isolated from the main application database.

## 8. Security Architecture

- HTTPS.
- Secure JWT signing keys.
- Hashed refresh-token storage.
- Password and OTP protection.
- Role-based authorization.
- CORS allowlist.
- API rate limiting.
- Audit logging.
- Secure secret configuration.
- Session revocation.

## 9. Deployment Architecture

The MVC application and API will be deployed as separate IIS applications.

Both will connect to the configured MTMS database and use the appropriate secure configuration.

## 10. Architecture Principles

1. Preserve Release 1 stability.
2. Reuse existing business logic.
3. Avoid unnecessary code duplication.
4. Keep controllers thin.
5. Keep secrets out of source control.
6. Test every important feature.
7. Prefer maintainable modular design.
8. Build APIs before mobile applications.