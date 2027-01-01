# MTMS Release 2 – API and Security

## 1. Release Overview

Release 2 expands the MTMS application beyond its original MVC-based functionality by introducing a versioned REST API, enhanced authentication, session management, security monitoring, and application logging.

The objective is to establish a stronger application foundation for future integrations and mobile-client development.

## 2. API Development

The REST API provides functionality across the following modules:

1. Authentication
2. Stations
3. Metro Lines
4. Station-Line Mapping
5. Station Routes
6. Route Calculation
7. Fare Policies
8. Fare Slabs
9. Fare Rules
10. Holiday Calendar
11. Fare Calculation
12. Token Issuance
13. Token Management
14. Gate Validation
15. Administration

API access is protected through authentication and role-based authorization where applicable.

## 3. Authentication and Account Management

Implemented functionality includes:

- JWT-based authentication
- Refresh token rotation
- Refresh token hashing
- Refresh token family tracking
- Refresh token reuse detection
- Token revocation and logout
- MVC account registration
- Email verification
- Resending email confirmation
- Forgot-password and reset-password workflows
- Google OAuth sign-in
- Authenticator-based TOTP multi-factor authentication
- MFA recovery codes

## 4. Security and Session Management

Release 2 introduces:

- User login history
- Login IP and browser information recording
- Suspicious login detection
- Security event recording
- Security event administration
- User session tracking
- Session revocation
- Password-reset-related session revocation
- Admin and Operator role-based authorization
- Authentication rate limiting
- Global IP-based rate limiting
- HTTP security headers
- Secure cookie configuration
- HTTPS redirection and HSTS configuration
- MVC antiforgery protection
- Content Security Policy in Report-Only mode

## 5. Logging and Database Changes

Serilog is configured for application logging in the MVC and API applications.

Release 2 also introduces database changes supporting:

- User login history
- Security events
- User sessions

These changes are maintained through Entity Framework Core migrations.

## 6. Architecture

The project retains its layered architecture:

- MTMS.Domain
- MTMS.Application
- MTMS.Infrastructure
- MTMS.Web
- MTMS.API
- MTMS.UnitTests
- MTMS.IntegrationTests

The API and MVC applications share the underlying application and infrastructure services where appropriate.

## 7. Verification Status

Release 2 verification includes:

- API endpoint testing through Postman
- Manual authentication workflow verification
- Manual security regression checks
- Role-based authorization checks
- Partial automated integration-test verification

The complete automated integration-test suite has not been verified as passing. Playwright end-to-end testing has been deferred.

Refer to [TESTING.md](TESTING.md) for the detailed status.

## 8. Deferred Work

The following items are intentionally outside the completed Release 2 scope:

- Playwright end-to-end automation
- Production deployment and hosting
- CI/CD pipeline implementation
- OpenTelemetry and additional monitoring
- Health-check implementation
- Further dependency vulnerability investigation
- SMS OTP authentication
- Additional advanced authentication mechanisms

Production hosting and deployment planning will be considered in a later release.

## 9. Release Boundary

Release 2 is considered functionally concluded for the current development stage.

The remaining deferred activities do not prevent the project from moving forward to future feature development. They must not be interpreted as completed or production-ready capabilities.