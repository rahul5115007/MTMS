
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class GateValidationService : IGateValidationService
{
    private readonly MTMSDbContext _context;

    public GateValidationService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ValidateAndUseTokenAsync(
        string tokenNumber,
        int gateStationId,
        CancellationToken cancellationToken = default)
    {
        tokenNumber = tokenNumber?.Trim() ?? string.Empty;

        var currentTime = DateTime.Now;
        var today = currentTime.Date;
        var tomorrow = today.AddDays(1);

        var station = await _context.Stations
            .AsNoTracking()
            .FirstOrDefaultAsync(
                s => s.Id == gateStationId && s.IsActive,
                cancellationToken);

        string resultMessage;
        bool isSuccessful = false;

        if (string.IsNullOrWhiteSpace(tokenNumber))
        {
            resultMessage = "Token number is required.";
        }
        else if (tokenNumber.Length > 50)
        {
            resultMessage = "Invalid token number.";
        }
        else if (gateStationId <= 0 || station == null)
        {
            resultMessage = "Invalid or inactive gate station.";
        }
        else
        {
            var updatedRows = await _context.TokenTransactions
                .Where(t =>
                    t.TokenNumber == tokenNumber &&
                    t.Status == "Issued" &&
                    t.JourneyDate >= today &&
                    t.JourneyDate < tomorrow &&
                    t.OriginStationId == gateStationId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.Status, "Used")
                    .SetProperty(t => t.UsedAt, currentTime),
                    cancellationToken);

            isSuccessful = updatedRows == 1;

            resultMessage = isSuccessful
                ? "Token accepted. Gate opened successfully."
                : "Invalid, expired, already-used, or wrong-station token.";
        }

        // Keep audit data within the database column's 50-character limit.
        var auditTokenNumber = tokenNumber.Length > 50
            ? tokenNumber[..47] + "..."
            : tokenNumber;

        var auditLog = new GateValidationLog
        {
            TokenNumber = auditTokenNumber,
            GateStationId = gateStationId,
            GateStationName = station?.StationName ?? "Unknown",
            AttemptedAt = currentTime,
            IsSuccessful = isSuccessful,
            ResultMessage = resultMessage
        };

        _context.GateValidationLogs.Add(auditLog);

        await _context.SaveChangesAsync(cancellationToken);

        return isSuccessful;
    }
}
