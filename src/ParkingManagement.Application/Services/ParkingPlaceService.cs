using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.Extensions.Logging;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.Common.Extensions;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Parking;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Application.Services;

public class ParkingPlaceService(
    IUnitOfWork unitOfWork,
    IMapper mapper,
    ILogger<ParkingPlaceService> logger) : IParkingPlaceService
{
    public async Task<PagedResult<ParkingPlaceDto>> GetAllAsync(ParkingPlaceQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.ParkingPlaces.Query();

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var term = parameters.Search.Trim();
            query = query.Where(p => p.Name.Contains(term));
        }

        return await query
            .ApplySorting(parameters.SortBy, parameters.SortDirection, p => p.Name)
            .ProjectTo<ParkingPlaceDto>(mapper.ConfigurationProvider)
            .ToPagedResultAsync(parameters.PageNumber, parameters.PageSize, cancellationToken);
    }

    public async Task<ParkingPlaceDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var place = await unitOfWork.ParkingPlaces.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(ParkingPlace), id);

        var dto = mapper.Map<ParkingPlaceDto>(place);
        dto.TotalSpots = await unitOfWork.ParkingSpots.CountAsync(s => s.ParkingPlaceId == id, cancellationToken);
        dto.OccupiedSpots = await unitOfWork.ParkingSpots.CountAsync(s => s.ParkingPlaceId == id && s.IsOccupied, cancellationToken);
        dto.AvailableSpots = dto.TotalSpots - dto.OccupiedSpots;
        return dto;
    }

    public async Task<ParkingPlaceDto> CreateAsync(CreateParkingPlaceDto dto, CancellationToken cancellationToken = default)
    {
        if (await unitOfWork.ParkingPlaces.AnyAsync(p => p.Name == dto.Name, cancellationToken))
        {
            throw new ConflictException($"A parking place named '{dto.Name}' already exists.");
        }

        var place = mapper.Map<ParkingPlace>(dto);

        // A new place automatically gets one spot per unit of capacity.
        for (var number = 1; number <= dto.Capacity; number++)
        {
            place.ParkingSpots.Add(new ParkingSpot { SpotNumber = number, IsOccupied = false });
        }

        await unitOfWork.ParkingPlaces.AddAsync(place, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Parking place {PlaceName} created with id {PlaceId} and {Capacity} spots",
            place.Name, place.Id, dto.Capacity);

        var result = mapper.Map<ParkingPlaceDto>(place);
        result.TotalSpots = dto.Capacity;
        result.AvailableSpots = dto.Capacity;
        return result;
    }

    public async Task<ParkingPlaceDto> UpdateAsync(int id, UpdateParkingPlaceDto dto, CancellationToken cancellationToken = default)
    {
        var place = await unitOfWork.ParkingPlaces.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(ParkingPlace), id);

        if (await unitOfWork.ParkingPlaces.AnyAsync(p => p.Name == dto.Name && p.Id != id, cancellationToken))
        {
            throw new ConflictException($"A parking place named '{dto.Name}' already exists.");
        }

        var currentSpotCount = await unitOfWork.ParkingSpots.CountAsync(s => s.ParkingPlaceId == id, cancellationToken);

        if (dto.Capacity > currentSpotCount)
        {
            var maxNumber = currentSpotCount == 0
                ? 0
                : unitOfWork.ParkingSpots.Query().Where(s => s.ParkingPlaceId == id).Max(s => s.SpotNumber);

            for (var number = maxNumber + 1; currentSpotCount < dto.Capacity; number++, currentSpotCount++)
            {
                await unitOfWork.ParkingSpots.AddAsync(
                    new ParkingSpot { ParkingPlaceId = id, SpotNumber = number, IsOccupied = false },
                    cancellationToken);
            }
        }
        else if (dto.Capacity < currentSpotCount)
        {
            var removable = unitOfWork.ParkingSpots.Query(asNoTracking: false)
                .Where(s => s.ParkingPlaceId == id)
                .OrderByDescending(s => s.SpotNumber)
                .Take(currentSpotCount - dto.Capacity)
                .ToList();

            if (removable.Any(s => s.IsOccupied))
            {
                throw new BusinessRuleException(
                    "Cannot reduce capacity: the spots that would be removed are currently occupied.");
            }

            foreach (var spot in removable)
            {
                unitOfWork.ParkingSpots.Remove(spot);
            }
        }

        mapper.Map(dto, place);
        unitOfWork.ParkingPlaces.Update(place);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Parking place {PlaceId} updated", id);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var place = await unitOfWork.ParkingPlaces.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(ParkingPlace), id);

        var hasAssignments = await unitOfWork.ParkingAssignments
            .AnyAsync(a => a.ParkingSpot.ParkingPlaceId == id, cancellationToken);
        if (hasAssignments)
        {
            throw new BusinessRuleException(
                "Cannot delete a parking place with parking history. Its spots have assignment records.");
        }

        unitOfWork.ParkingPlaces.Remove(place);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Parking place {PlaceId} deleted", id);
    }
}
