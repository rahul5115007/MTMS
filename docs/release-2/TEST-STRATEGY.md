# MTMS Release 2 — Testing Strategy

## 1. Objective

Ensure Release 2 features are reliable, secure, maintainable and compatible with the existing MTMS Release 1 application.

Testing will be performed continuously throughout development.

## 2. Testing Levels

### Unit Testing
Framework: xUnit

Test:
- Application service methods.
- Fare calculation.
- Route calculation.
- Token management.
- Authentication-related business logic.
- Input validation.
- Error handling.

### API Integration Testing
Framework:
- xUnit.
- HttpClient.
- ASP.NET Core WebApplicationFactory where appropriate.

Test:
- API endpoint responses.
- Authentication and authorization.
- Database operations.
- Request validation.
- Error responses.
- Refresh token lifecycle.

### Postman Testing

Create collections for:

1. Authentication
2. Stations
3. Metro Lines
4. Route Calculation
5. Fare Calculation
6. Token Issuance
7. Token Management
8. Gate Validation
9. Administration
10. Security and Negative Tests

Test:
- Successful requests.
- Invalid requests.
- Missing fields.
- Unauthorized access.
- Forbidden access.
- Boundary conditions.
- Response schemas.

### End-to-End Testing
Framework: Playwright

Test:
- MVC login.
- Admin and Operator navigation.
- Critical MVC workflows.
- API authentication workflows.
- Token issuance.
- Fare calculation.
- Gate validation.

## 3. Database Isolation

Use separate databases:

| Database | Purpose |
|---|---|
| MTMSDB | Main application |
| MTMSIntegrationTestsDB | Integration testing |
| MTMSE2ETestDB | E2E testing |

Never use the main application database for automated test data.

## 4. Authentication Testing

Test:
- Valid login.
- Invalid login.
- Expired JWT.
- Invalid JWT signature.
- Refresh token rotation.
- Revoked refresh token.
- Refresh token reuse.
- Logout.
- Logout from all devices.
- Email OTP verification.
- SMS OTP verification.
- TOTP verification.
- Recovery code usage.
- Google OAuth failures.
- Role-based authorization.

## 5. API Security Testing

Test:
- Authentication requirements.
- Admin and Operator permissions.
- Invalid input handling.
- SQL injection protections.
- Rate limiting.
- Sensitive information exposure.
- Token storage and revocation.
- CORS configuration.
- Error response security.

Perform an OWASP-based security assessment.

## 6. Regression Testing

After every major feature:
- Build the complete solution.
- Run unit tests.
- Run integration tests.
- Run relevant Postman tests.
- Verify the existing MVC application.
- Run critical E2E tests.

## 7. CI/CD Preparation

Future automation:
- GitHub repository integration.
- Automated builds.
- Automated test execution.
- Postman/Newman collection execution.
- Playwright test execution.
- Test result reporting.

Jenkins automation can be introduced after the testing framework is stable.

## 8. Defect Management

Each defect should have:
- Description.
- Reproduction steps.
- Expected result.
- Actual result.
- Severity.
- Priority.
- Fix commit.
- Retest result.

## 9. Definition of Done

A feature is complete when:
- Its acceptance criteria are met.
- Relevant automated tests pass.
- Negative scenarios are covered.
- No critical unresolved regression exists.
- Documentation is updated.
- Changes are committed using Conventional Commits.