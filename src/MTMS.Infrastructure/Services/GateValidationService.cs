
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
        int gateStationId)
    {
        tokenNumber = tokenNumber?.Trim() ?? string.Empty;

        var station = await _context.Stations
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.Id == gateStationId && s.IsActive);

        string resultMessage;
        bool isSuccessful = false;

        if (string.IsNullOrWhiteSpace(tokenNumber))
        {
            resultMessage = "Token number is required.";
        }
        else if (station == null)
        {
            resultMessage = "Invalid or inactive gate station.";
        }
        else
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var updatedRows = await _context.TokenTransactions
                .Where(t =>
                    t.TokenNumber == tokenNumber &&
                    t.Status == "Issued" &&
                    t.JourneyDate >= today &&
                    t.JourneyDate < tomorrow &&
                    t.OriginStationId == gateStationId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.Status, "Used")
                    .SetProperty(t => t.UsedAt, DateTime.Now));

            isSuccessful = updatedRows == 1;

            resultMessage = isSuccessful
                ? "Token accepted. Gate opened successfully."
                : "Invalid, expired, already-used, or wrong-station token.";
        }

        var auditLog = new GateValidationLog
        {
            TokenNumber = tokenNumber,
            GateStationId = gateStationId,
            GateStationName = station?.StationName ?? "Unknown",
            AttemptedAt = DateTime.Now,
            IsSuccessful = isSuccessful,
            ResultMessage = resultMessage
        };

        _context.GateValidationLogs.Add(auditLog);
        await _context.SaveChangesAsync();

        return isSuccessful;
    }
}
