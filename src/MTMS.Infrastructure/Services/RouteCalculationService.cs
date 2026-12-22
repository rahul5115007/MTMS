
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
        int destinationStationId)
    {
        var stations = await _context.Stations
            .AsNoTracking()
            .Where(s => s.IsActive)
            .ToListAsync();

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
            .ToListAsync();

        var graph = stations.ToDictionary(
            s => s.Id,
            s => new List<(int NeighborId, decimal Distance)>());

        foreach (var route in routes)
        {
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
            priorityQueue.TryDequeue(
                out int currentStationId,
                out decimal currentDistance);

            if (currentDistance != distances[currentStationId])
                continue;

            if (currentStationId == destinationStationId)
                break;

            foreach (var connection in graph[currentStationId])
            {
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
            if (!previousStations.TryGetValue(currentId, out currentId))
                return null;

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
