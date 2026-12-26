# MTMS Release 2 — Database Design

## 1. Existing Database

Main database: `MTMSDB`

Existing database technology:
- Microsoft SQL Server.
- Entity Framework Core.
- ASP.NET Core Identity.

Release 2 will extend the existing database through controlled EF Core migrations.

## 2. Existing Tables

The existing Release 1 database contains the following business tables:

- Stations
- MetroLines
- StationLines
- StationRoutes
- FarePolicies
- FareSlabs
- FareRules
- HolidayCalendars
- TokenTransactions
- GateValidationLogs
- UserAuditLogs

Identity-related tables are also maintained through ASP.NET Core Identity.

## 3. Proposed New Database Features

The following are design proposals. Actual tables and relationships will be finalized after inspecting the existing schema.

### Refresh Token Management

Possible table: `RefreshTokens`

Proposed fields:
- Id
- UserId
- TokenHash
- CreatedAt
- ExpiresAt
- RevokedAt
- ReplacedByTokenId
- CreatedByIp
- RevokedByIp

Purpose:
- Secure refresh token persistence.
- Token rotation.
- Token revocation.
- Reuse detection.

### Login History

Possible table: `LoginHistory`

Proposed fields:
- Id
- UserId
- LoginTime
- AuthenticationMethod
- IsSuccessful
- IpAddress
- UserAgent
- FailureReason

Purpose:
- Track authentication activity.
- Investigate suspicious login attempts.

### Authenticator MFA

Possible table: `UserMfaSettings`

Proposed fields:
- Id
- UserId
- IsTotpEnabled
- EncryptedTotpSecret
- CreatedAt
- EnabledAt

Purpose:
- Store TOTP enrollment information.
- Protect authenticator secrets.

### Recovery Codes

Possible table: `UserRecoveryCodes`

Proposed fields:
- Id
- UserId
- CodeHash
- CreatedAt
- UsedAt

Purpose:
- Store one-time recovery codes securely.

### Security Sessions

Session information may be managed through refresh-token records rather than duplicating session data.

Additional session fields or tables will be considered only if required.

## 4. OTP Storage

Email and SMS OTP records may use a shared table or separate storage depending on the final implementation.

Required considerations:
- User ID.
- OTP hash.
- Purpose.
- Delivery channel.
- Expiration time.
- Verification time.
- Failed attempt count.
- Resend limits.

Never store plaintext OTP values.

## 5. Database Relationships

Proposed relationships:

- One user can have multiple refresh-token records.
- One user can have multiple login-history records.
- One user can have one authenticator enrollment.
- One user can have multiple recovery codes.
- One user can have multiple OTP verification records.

Relationships must be checked against the existing Identity user model.

## 6. Database Strategy

- `MTMSDB`: Main application database.
- `MTMSIntegrationTestsDB`: Integration test database.
- `MTMSE2ETestDB`: Planned isolated E2E test database.

Automated tests must never modify the main database.

## 7. Migration Strategy

1. Inspect existing entities and database schema.
2. Design new entities and relationships.
3. Update EF Core configurations.
4. Generate migrations.
5. Review migration scripts before applying them.
6. Back up the database before important schema changes.
7. Apply migrations to the appropriate database.
8. Verify existing Release 1 functionality.

## 8. Data Protection

- Never store plaintext passwords.
- Hash refresh tokens and recovery codes.
- Encrypt TOTP secrets.
- Protect encryption keys outside source control.
- Avoid logging OTPs and authentication secrets.
- Apply appropriate data retention policies.

## 9. Important Implementation Rule

Do not create database tables or migrations based only on this proposal.

Inspect the actual Release 1 schema, Identity configuration and existing entities first. Avoid duplicate tables or unnecessary data storage.