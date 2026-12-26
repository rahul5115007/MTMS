# MTMS Release 2 Roadmap

**Project:** Metro Token Management System
**Release:** 2.0.0
**Objective:** Security, REST API and Mobile Readiness
**Status:** Planning

## 1. Objective

Extend MTMS Release 1 into a secure backend platform that supports the existing MVC application and future mobile applications through REST APIs.

Release 1 remains the stable baseline.

## 2. Architecture Decisions

- Retain the existing layered architecture.
- Create a separate ASP.NET Core Web API project named MTMS.API.
- Target .NET 10.
- Reuse Application, Domain and Infrastructure layers.
- Continue using SQL Server and ASP.NET Core Identity.
- Use JWT authentication for API clients.
- Use short-lived access tokens and secure rotating refresh tokens.
- Use DTOs instead of exposing database entities.
- Keep the existing MVC application functional.
- Build APIs before starting mobile application development.
- Retain a modular monolith architecture.

## 3. Implementation Phases

### Phase 1 — API Infrastructure
- Create MTMS.API.
- Configure dependency injection.
- Configure Swagger/OpenAPI.
- Implement API versioning.
- Add centralized exception handling.
- Configure validation, logging, CORS and rate limiting.

### Phase 2 — JWT Authentication
- Integrate Identity with JWT.
- Implement login and token generation.
- Implement refresh token rotation and revocation.
- Implement Admin and Operator authorization.

### Phase 3 — Core REST APIs
- Stations API.
- Metro Lines API.
- Route Calculation API.
- Fare Calculation API.
- Token Management API.
- Gate Validation API.

### Phase 4 — Email, SMS and MFA
- Email verification and OTP.
- SMS OTP through an external provider.
- TOTP authenticator applications.
- Recovery codes.
- MFA enrollment and verification.

### Phase 5 — Google OAuth
- Google sign-in.
- Secure account linking.
- MTMS token issuance after successful authentication.

### Phase 6 — Security Monitoring
- Login history.
- IP and device tracking.
- Session management.
- Suspicious activity detection.
- Security alerts and audit logging.

### Phase 7 — Quality Engineering
- Postman API collection.
- xUnit API integration tests.
- Playwright end-to-end testing.
- Regression testing.
- OWASP-based security assessment.

Testing will also happen continuously during implementation, not just at the end.

### Phase 8 — Release Preparation
- Complete documentation.
- Final regression testing.
- IIS deployment.
- Security and configuration verification.
- Release sign-off.

## 4. Out of Scope

- Mobile application development.
- AI chatbot and best-fare recommendations.
- Physical gate hardware integration.
- Payment gateway.
- Revenue and accounting modules.
- Microservices conversion.

## 5. Git Workflow

- `main`: Stable releases.
- `develop`: Release 2 integration.
- `feature/*`: Individual development tasks.
- Use pull requests to merge feature branches into develop.
- Use Conventional Commits.

Commit format:

`type(scope): short description`

Examples:

- `feat(api): add station listing endpoint`
- `test(api): add station integration tests`
- `fix(auth): validate expired refresh tokens`
- `docs(release-2): add project roadmap`

## 6. Database Strategy

- MTMSDB: Main application database.
- MTMSIntegrationTestsDB: Integration testing database.
- MTMSE2ETestDB: Planned isolated E2E testing database.

Do not use the main database for automated test data.

## 7. Release 2 Completion Criteria

- Separate API project works successfully.
- Existing MVC application remains functional.
- JWT and refresh token lifecycle works securely.
- Core REST APIs are implemented and tested.
- Planned authentication methods work.
- Role-based access is enforced.
- Security monitoring is implemented.
- Automated tests pass.
- IIS deployment succeeds.
- Technical documentation is complete.