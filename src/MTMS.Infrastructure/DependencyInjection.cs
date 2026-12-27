
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Services;
using MTMS.Infrastructure.Configuration;


namespace MTMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMTMSInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<MTMSDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("MTMSConnection")));

        services.AddScoped<IStationService, StationService>();
        services.AddScoped<IMetroLineService, MetroLineService>();
        services.AddScoped<IStationLineService, StationLineService>();
        services.AddScoped<IFarePolicyService, FarePolicyService>();
        services.AddScoped<IFareSlabService, FareSlabService>();
        services.AddScoped<IFareRuleService, FareRuleService>();
        services.AddScoped<IHolidayCalendarService, HolidayCalendarService>();
        services.AddScoped<IStationRouteService, StationRouteService>();
        services.AddScoped<IRouteCalculationService, RouteCalculationService>();
        services.AddScoped<IFareCalculationService, FareCalculationService>();
        services.AddScoped<ITokenIssuanceService, TokenIssuanceService>();
        services.AddScoped<ITokenManagementService, TokenManagementService>();
        services.AddScoped<IGateValidationService, GateValidationService>();
        services.AddScoped<IAdministrationService, AdministrationService>();
        services.Configure<EmailSettings>(
        configuration.GetSection("EmailSettings"));

        services.AddScoped<IEmailService, EmailService>();
        services.Configure<EmailOtpSettings>(
    configuration.GetSection("EmailOtpSettings"));

        services.AddScoped<IEmailOtpService, EmailOtpService>();

        return services;
    }
}
