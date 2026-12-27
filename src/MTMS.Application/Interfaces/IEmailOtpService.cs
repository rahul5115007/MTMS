namespace MTMS.Application.Interfaces;

public interface IEmailOtpService
{
    Task<bool> RequestOtpAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<EmailOtpVerificationResult> VerifyOtpAsync(
        string email,
        string otp,
        CancellationToken cancellationToken = default);
}

public enum EmailOtpVerificationResult
{
    Success,
    InvalidOrExpired,
    TooManyAttempts,
    AccountUnavailable,
    RequestNotAllowed
}