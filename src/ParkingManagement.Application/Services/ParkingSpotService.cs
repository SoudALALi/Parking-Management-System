using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.Common.Extensions;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Parking;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Application.Services;

public class ParkingSpotService(
    IUnitOfWork unitOfWork,
    IMapper mapper,
    ILogger<ParkingSpotService> logger) : IParkingSpotService
{
    public async Task<PagedResult<ParkingSpotDto>> GetAllAsync(ParkingSpotQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.ParkingSpots.Query();

        if (parameters.ParkingPlaceId.HasValue)
        {
            query = query.Where(s => s.ParkingPlaceId == parameters.ParkingPlaceId.Value);
        }

        if (parameters.IsOccupied.HasValue)
        {
            query = query.Where(s => s.IsOccupied == parameters.IsOccupied.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var term = parameters.Search.Trim();
            query = query.Where(s => s.ParkingPlace.Name.Contains(term));
        }

        return await query
            .ApplySorting(parameters.SortBy, parameters.SortDirection, s => s.Id)
            .ProjectTo<ParkingSpotDto>(mapper.ConfigurationProvider)
            .ToPagedResultAsync(parameters.PageNumber, parameters.PageSize, cancellationToken);
    }

    public async Task<ParkingSpotDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var dto = await unitOfWork.ParkingSpots.Query()
            .Where(s => s.Id == id)
            .ProjectTo<ParkingSpotDto>(mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(ParkingSpot), id);

        return dto;
    }

    public async Task<ParkingSpotDto> CreateAsync(CreateParkingSpotDto dto, CancellationToken cancellationToken = default)
    {
        var place = await unitOfWork.ParkingPlaces.GetByIdAsync(dto.ParkingPlaceId, cancellationToken)
            ?? throw new NotFoundException(nameof(ParkingPlace), dto.ParkingPlaceId);

        var spotCount = await unitOfWork.ParkingSpots.CountAsync(s => s.ParkingPlaceId == dto.ParkingPlaceId, cancellationToken);
        if (spotCount >= place.Capacity)
        {
            throw new BusinessRuleException(
                $"Parking place '{place.Name}' is at full capacity ({place.Capacity} spots).");
        }

        var duplicateNumber = await unitOfWork.ParkingSpots.AnyAsync(
            s => s.ParkingPlaceId == dto.ParkingPlaceId && s.SpotNumber == dto.SpotNumber, cancellationToken);
        if (duplicateNumber)
        {
            throw new ConflictException(
                $"Spot number {dto.SpotNumber} already exists in parking place '{place.Name}'.");
        }

        var spot = mapper.Map<ParkingSpot>(dto);
        spot.IsOccupied = false;

        await unitOfWork.ParkingSpots.AddAsync(spot, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Parking spot {SpotNumber} created in place {PlaceId}", spot.SpotNumber, place.Id);
        return await GetByIdAsync(spot.Id, cancellationToken);
    }

    public async Task<ParkingSpotDto> UpdateAsync(int id, UpdateParkingSpotDto dto, CancellationToken cancellationToken = default)
    {
        var spot = await unitOfWork.ParkingSpots.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(ParkingSpot), id);

        var duplicateNumber = await unitOfWork.ParkingSpots.AnyAsync(
            s => s.ParkingPlaceId == spot.ParkingPlaceId && s.SpotNumber == dto.SpotNumber && s.Id != id,
            cancellationToken);
        if (duplicateNumber)
        {
            throw new ConflictException($"Spot number {dto.SpotNumber} already exists in this parking place.");
        }

        spot.SpotNumber = dto.SpotNumber;
        unitOfWork.ParkingSpots.Update(spot);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Parking spot {SpotId} updated", id);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var spot = await unitOfWork.ParkingSpots.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(ParkingSpot), id);

        if (spot.IsOccupied)
        {
            throw new BusinessRuleException("Cannot delete an occupied parking spot. Release the car first.");
        }

        if (await unitOfWork.ParkingAssignments.AnyAsync(a => a.ParkingSpotId == id, cancellationToken))
        {
            throw new BusinessRuleException("Cannot delete a parking spot with parking history.");
        }

        unitOfWork.ParkingSpots.Remove(spot);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Parking spot {SpotId} deleted", id);
    }
}
