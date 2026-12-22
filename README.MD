# MTMS – Metro Token Management System

MTMS is an ASP.NET Core MVC-based metro token management and fare calculation system inspired by DMRC operations. It simulates metro station management, route calculation, fare processing, token issuance, and automated gate validation.

## Features

- Station and metro line management
- Station-line mapping and route management
- Distance-based fare calculation
- Fare policies, fare slabs, and fare rules
- Holiday calendar management
- Metro token issuance with cash payment simulation
- Gate validation and duplicate token prevention
- Admin and Operator role-based authentication
- User management and audit logging
- SQL Server database integration

## Technology Stack

- C#
- ASP.NET Core MVC
- Entity Framework Core
- SQL Server
- ASP.NET Core Identity
- xUnit
- HTML, CSS, Bootstrap

## Architecture

The project follows a layered architecture:

- **MTMS.Domain** – Domain entities and business models
- **MTMS.Application** – Application interfaces and business logic
- **MTMS.Infrastructure** – Database access and service implementations
- **MTMS.Web** – MVC controllers, views, and web application
- **MTMS.UnitTests** – Unit testing
- **MTMS.IntegrationTests** – SQL Server integration testing

## Testing

Release 1 verification includes:

- 152 reported passing integration test cases
- End-to-end application workflow verification
- Admin and Operator authorization checks
- Fare calculation and token issuance checks
- Gate validation and duplicate token rejection
- Database persistence verification
- Release configuration build and regression testing

## Project Scope

MTMS is an educational and simulation project. It does not connect to physical DMRC gates or payment infrastructure.

Fare configurations are project test data and should not be treated as official DMRC fare information.

## Future Improvements

Planned for future releases:

- Enhanced error handling and centralized logging
- Production deployment improvements
- Advanced security and session management
- Additional monitoring and diagnostics

## Project Purpose

To demonstrate practical software development, layered architecture, database management, authentication, business logic implementation, and software testing through a metro token management simulation.