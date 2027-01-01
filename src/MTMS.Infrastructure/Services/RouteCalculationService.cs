
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Models;
using MTMS.Infrastructure.Data;

namespace MTMS.Infrastructure.Services;

public class RouteCalculationService : IRouteCalculationService
{
    private readonly MTMSDbContext _context;

    public RouteCalculationService(MTMSDbContext context)
    {
        _context = context;
    }

    public async Task<RouteResult?> CalculateShortestRouteAsync(
        int originStationId,
        int destinationStationId,
        CancellationToken cancellationToken = default)
    {
        if (originStationId <= 0 || destinationStationId <= 0)
            return null;

        var stations = await _context.Stations
            .AsNoTracking()
            .Where(s => s.IsActive)
            .Select(s => new
            {
                s.Id,
                s.StationName
            })
            .ToListAsync(cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        var stationDictionary = stations.ToDictionary(s => s.Id);

        if (!stationDictionary.ContainsKey(originStationId) ||
            !stationDictionary.ContainsKey(destinationStationId))
        {
            return null;
        }

        if (originStationId == destinationStationId)
        {
            var station = stationDictionary[originStationId];

            return new RouteResult
            {
                OriginStationId = originStationId,
                DestinationStationId = destinationStationId,
                TotalDistanceKm = 0,
                StationIds = new List<int> { originStationId },
                StationNames = new List<string> { station.StationName }
            };
        }

        var routes = await _context.StationRoutes
            .AsNoTracking()
            .Where(r => r.IsActive)
            .Select(r => new
            {
                r.FromStationId,
                r.ToStationId,
                r.DistanceKm
            })
            .ToListAsync(cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        var graph = stations.ToDictionary(
            s => s.Id,
            s => new List<(int NeighborId, decimal Distance)>());

        foreach (var route in routes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!graph.ContainsKey(route.FromStationId) ||
                !graph.ContainsKey(route.ToStationId))
            {
                continue;
            }

            graph[route.FromStationId].Add(
                (route.ToStationId, route.DistanceKm));

            graph[route.ToStationId].Add(
                (route.FromStationId, route.DistanceKm));
        }

        var distances = stations.ToDictionary(
            s => s.Id,
            s => decimal.MaxValue);

        var previousStations = new Dictionary<int, int>();

        var priorityQueue = new PriorityQueue<int, decimal>();

        distances[originStationId] = 0;

        priorityQueue.Enqueue(originStationId, 0);

        while (priorityQueue.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            priorityQueue.TryDequeue(
                out int currentStationId,
                out decimal currentDistance);

            if (currentDistance != distances[currentStationId])
                continue;

            if (currentStationId == destinationStationId)
                break;

            foreach (var connection in graph[currentStationId])
            {
                cancellationToken.ThrowIfCancellationRequested();

                decimal newDistance =
                    currentDistance + connection.Distance;

                if (newDistance < distances[connection.NeighborId])
                {
                    distances[connection.NeighborId] = newDistance;

                    previousStations[connection.NeighborId] =
                        currentStationId;

                    priorityQueue.Enqueue(
                        connection.NeighborId,
                        newDistance);
                }
            }
        }

        if (distances[destinationStationId] == decimal.MaxValue)
            return null;

        var stationIds = new List<int>();

        int currentId = destinationStationId;

        stationIds.Add(currentId);

        while (currentId != originStationId)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!previousStations.TryGetValue(
                currentId,
                out int previousStationId))
            {
                return null;
            }

            currentId = previousStationId;

            stationIds.Add(currentId);
        }

        stationIds.Reverse();

        return new RouteResult
        {
            OriginStationId = originStationId,
            DestinationStationId = destinationStationId,
            TotalDistanceKm = distances[destinationStationId],
            StationIds = stationIds,
            StationNames = stationIds
                .Select(id => stationDictionary[id].StationName)
                .ToList()
        };
    }
}
