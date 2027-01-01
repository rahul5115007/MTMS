# MTMS – Metro Token Management System

MTMS is an ASP.NET Core-based metro token management and fare calculation simulation inspired by DMRC operations. It supports station and metro line management, route calculation, fare processing, token issuance, gate validation, and administrative operations.

The project is developed in releases. Release 1 established the core metro management workflows, while Release 2 expanded the application with REST APIs, authentication capabilities, and security features.

## Features

### Core Metro Management
- Station and metro line management
- Station-line mapping and route management
- Distance-based fare calculation
- Fare policies, fare slabs, and fare rules
- Holiday calendar management
- Metro token issuance with cash payment simulation
- Gate validation and duplicate token prevention
- Admin and Operator role-based access
- User management and audit logging

### Release 2 – API and Security
- Versioned REST API
- JWT authentication and refresh token management
- Email verification and password recovery
- Google OAuth sign-in
- Authenticator-based TOTP multi-factor authentication
- MFA recovery codes
- User login history
- Suspicious login detection and security event logging
- User session management and revocation
- Role-based API authorization
- Authentication rate limiting
- HTTP security headers and application logging

## Technology Stack

- C#
- ASP.NET Core MVC and Web API
- Entity Framework Core
- SQL Server
- ASP.NET Core Identity
- JWT authentication
- xUnit
- HTML, CSS, Bootstrap
- Serilog
- Postman

## Architecture

The project follows a layered architecture:

- **MTMS.Domain** – Domain entities and business models
- **MTMS.Application** – Application interfaces and abstractions
- **MTMS.Infrastructure** – Database access and service implementations
- **MTMS.Web** – MVC controllers, views, and web application
- **MTMS.API** – REST API controllers and API configuration
- **MTMS.UnitTests** – Unit testing
- **MTMS.IntegrationTests** – SQL Server integration testing

## Testing

### Release 1
Release 1 verification included:

- 152 reported passing integration test cases
- End-to-end application workflow verification
- Admin and Operator authorization checks
- Fare calculation and token issuance checks
- Gate validation and duplicate token rejection
- Database persistence verification
- Release configuration build and regression testing

### Release 2
Release 2 verification includes:

- API testing through Postman
- Manual authentication workflow verification
- Manual security regression checks
- Role-based authorization checks
- Partial automated integration-test verification

The complete Release 2 integration-test suite and Playwright end-to-end testing remain outstanding.

See [Release 2 Documentation](docs/release-2/RELEASE-2.md) and [Testing Documentation](docs/release-2/TESTING.md).

## Project Scope

MTMS is an educational and simulation project. It does not connect to physical DMRC gates or payment infrastructure.

Fare configurations are project test data and should not be treated as official DMRC fare information.

## Future Improvements

The following activities are deferred to future releases:

- Playwright end-to-end automation
- Production deployment and hosting
- CI/CD automation
- Extended monitoring and diagnostics
- Further dependency and security maintenance

## Project Purpose

To demonstrate practical software development, layered architecture, database management, authentication, REST API development, business logic implementation, and software testing through a metro token management simulation.