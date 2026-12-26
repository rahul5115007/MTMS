# MTMS Release 2 — Authentication Design

## 1. Objective

Implement secure authentication for the existing MTMS MVC website and the new REST API, while preparing for future mobile applications.

## 2. Authentication Architecture

### MVC Website
- Continue using ASP.NET Core Identity cookie authentication.
- Preserve existing Admin and Operator roles.
- Avoid breaking existing login workflows.

### REST API
- Use JWT Bearer authentication.
- Generate short-lived access tokens.
- Use refresh tokens for session renewal.
- Support role-based authorization.

## 3. JWT Access Tokens

Access tokens will:
- Be digitally signed.
- Have a short configurable lifetime.
- Contain user ID and required role claims.
- Be transmitted using the Authorization Bearer header.
- Be validated for signature, issuer, audience and expiration.

Signing keys must be stored outside source control.

## 4. Refresh Tokens

- Generate cryptographically secure random refresh tokens.
- Store only hashed refresh tokens in the database.
- Rotate refresh tokens after successful use.
- Revoke tokens on logout.
- Support logout from all devices.
- Detect reuse of revoked refresh tokens.
- Track session expiration and revocation.

## 5. Email OTP

- Verify user email addresses.
- Generate time-limited OTPs.
- Store OTPs securely.
- Enforce retry and resend limits.
- Prevent OTP reuse.
- Avoid exposing whether an account exists during recovery flows.

## 6. SMS OTP

- Integrate a third-party SMS provider.
- Verify mobile numbers.
- Generate time-limited OTPs.
- Apply retry and resend limits.
- Prevent brute-force attempts.
- Keep provider credentials outside source control.

## 7. Authenticator Application MFA

Support standards-based TOTP authentication.

Compatible applications include:
- Microsoft Authenticator.
- Google Authenticator.
- Other TOTP-compatible authenticator applications.

Features:
- MFA enrollment.
- QR code generation.
- Secret-key protection.
- TOTP verification.
- Recovery codes.
- Secure MFA disablement.

## 8. Google OAuth

- Use Google OpenID Connect/OAuth.
- Validate identity tokens.
- Verify issuer and audience.
- Link accounts only after appropriate ownership verification.
- Prevent accidental account takeover.
- Issue MTMS JWT and refresh tokens after successful authentication.

## 9. Recovery Codes

- Generate one-time recovery codes.
- Store only secure hashes.
- Allow each code to be used once.
- Require secure identity verification before regeneration.

## 10. Password Security

- Continue using ASP.NET Core Identity password hashing.
- Enforce appropriate password policies.
- Support secure password reset.
- Apply account lockout and rate limiting.
- Never store plaintext passwords.

## 11. Session Management

- Track individual refresh-token sessions.
- Allow users to view active sessions.
- Support individual session revocation.
- Support logout from all devices.
- Record relevant authentication events.

## 12. Security Monitoring

Record:
- Successful login.
- Failed login.
- Password reset.
- Email verification.
- MFA enrollment and removal.
- Refresh token rotation.
- Session revocation.
- Suspicious authentication activity.

Avoid storing passwords, OTP values or raw refresh tokens in logs.

## 13. Implementation Principles

1. Preserve existing MVC authentication.
2. Implement JWT foundation before additional authentication methods.
3. Implement email verification before relying on email-based recovery.
4. Implement authenticator MFA using TOTP standards.
5. Integrate external providers only after selecting and configuring them.
6. Test every authentication flow.
7. Keep credentials and secrets outside Git.

## 14. Security Considerations

Email and SMS OTP provide additional verification but are not phishing-resistant.

TOTP authenticator applications are stronger than SMS OTP in many scenarios, but are still vulnerable to phishing.

Passkeys/WebAuthn may be considered as a future enhancement.

All authentication methods must have appropriate rate limits, expiry rules, recovery procedures and audit records.