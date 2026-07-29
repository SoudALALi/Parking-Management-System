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
using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Application.Services;

public class ParkingAssignmentService(
    IUnitOfWork unitOfWork,
    IMapper mapper,
    ICurrentUserService currentUser,
    ILogger<ParkingAssignmentService> logger) : IParkingAssignmentService
{
    public async Task<PagedResult<ParkingAssignmentDto>> GetAllAsync(ParkingAssignmentQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.ParkingAssignments.Query();

        if (currentUser.IsCompanyScoped)
        {
            query = query.Where(a => a.Car.CompanyId == currentUser.CompanyId);
        }

        if (parameters.CarId.HasValue)
        {
            query = query.Where(a => a.CarId == parameters.CarId.Value);
        }

        if (parameters.ParkingSpotId.HasValue)
        {
            query = query.Where(a => a.ParkingSpotId == parameters.ParkingSpotId.Value);
        }

        if (parameters.ParkingPlaceId.HasValue)
        {
            query = query.Where(a => a.ParkingSpot.ParkingPlaceId == parameters.ParkingPlaceId.Value);
        }

        if (parameters.Status.HasValue)
        {
            query = query.Where(a => a.Status == parameters.Status.Value);
        }

        if (parameters.FromDate.HasValue)
        {
            query = query.Where(a => a.AssignedDate >= parameters.FromDate.Value);
        }

        if (parameters.ToDate.HasValue)
        {
            query = query.Where(a => a.AssignedDate <= parameters.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var term = parameters.Search.Trim();
            query = query.Where(a =>
                a.Car.PlateNumber.Contains(term) ||
                a.ParkingSpot.ParkingPlace.Name.Contains(term));
        }

        return await query
            .ApplySorting(parameters.SortBy, parameters.SortDirection, a => a.AssignedDate)
            .ProjectTo<ParkingAssignmentDto>(mapper.ConfigurationProvider)
            .ToPagedResultAsync(parameters.PageNumber, parameters.PageSize, cancellationToken);
    }

    public async Task<ParkingAssignmentDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var dto = await unitOfWork.ParkingAssignments.Query()
            .Where(a => a.Id == id)
            .ProjectTo<ParkingAssignmentDto>(mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(ParkingAssignment), id);

        return dto;
    }

    public async Task<ParkingAssignmentDto> AssignAsync(CreateParkingAssignmentDto dto, CancellationToken cancellationToken = default)
    {
        var car = await unitOfWork.Cars.GetByIdAsync(dto.CarId, cancellationToken)
            ?? throw new NotFoundException(nameof(Car), dto.CarId);

        if (!car.IsActive)
        {
            throw new BusinessRuleException($"Car '{car.PlateNumber}' is inactive and cannot be parked.");
        }

        EnsureCompanyAccess(car.CompanyId);

        var activeAssignment = await unitOfWork.ParkingAssignments.GetActiveByCarIdAsync(dto.CarId, cancellationToken);
        if (activeAssignment is not null)
        {
            throw new BusinessRuleException(
                $"Car '{car.PlateNumber}' already has an active parking assignment.");
        }

        ParkingSpot spot;
        if (dto.ParkingSpotId.HasValue)
        {
            spot = await unitOfWork.ParkingSpots.GetByIdAsync(dto.ParkingSpotId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(ParkingSpot), dto.ParkingSpotId.Value);

            if (spot.IsOccupied ||
                await unitOfWork.ParkingAssignments.GetActiveBySpotIdAsync(spot.Id, cancellationToken) is not null)
            {
                throw new ConflictException($"Parking spot {spot.SpotNumber} is already occupied.");
            }
        }
        else
        {
            spot = await unitOfWork.ParkingSpots.GetFirstAvailableSpotAsync(cancellationToken)
                ?? throw new BusinessRuleException("No free parking spot is available. The parking is full.");
        }

        var assignment = new ParkingAssignment
        {
            CarId = car.Id,
            ParkingSpotId = spot.Id,
            AssignedDate = DateTime.UtcNow,
            Status = ParkingStatus.Active
        };

        spot.IsOccupied = true;
        unitOfWork.ParkingSpots.Update(spot);
        await unitOfWork.ParkingAssignments.AddAsync(assignment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Car {PlateNumber} assigned to spot {SpotId} (assignment {AssignmentId})",
            car.PlateNumber, spot.Id, assignment.Id);

        return await GetByIdAsync(assignment.Id, cancellationToken);
    }

    public async Task<ParkingAssignmentDto> ReleaseAsync(int assignmentId, CancellationToken cancellationToken = default)
    {
        var assignment = await unitOfWork.ParkingAssignments.GetByIdAsync(assignmentId, cancellationToken)
            ?? throw new NotFoundException(nameof(ParkingAssignment), assignmentId);

        if (assignment.Status == ParkingStatus.Released)
        {
            throw new BusinessRuleException("This parking assignment has already been released.");
        }

        var car = await unitOfWork.Cars.GetByIdAsync(assignment.CarId, cancellationToken);
        if (car is not null)
        {
            EnsureCompanyAccess(car.CompanyId);
        }

        assignment.Status = ParkingStatus.Released;
        assignment.ReleasedDate = DateTime.UtcNow;
        unitOfWork.ParkingAssignments.Update(assignment);

        var spot = await unitOfWork.ParkingSpots.GetByIdAsync(assignment.ParkingSpotId, cancellationToken);
        if (spot is not null)
        {
            spot.IsOccupied = false;
            unitOfWork.ParkingSpots.Update(spot);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Parking assignment {AssignmentId} released; spot {SpotId} is free again",
            assignmentId, assignment.ParkingSpotId);

        return await GetByIdAsync(assignmentId, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var assignment = await unitOfWork.ParkingAssignments.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(ParkingAssignment), id);

        if (assignment.Status == ParkingStatus.Active)
        {
            throw new BusinessRuleException("Cannot delete an active parking assignment. Release it first.");
        }

        unitOfWork.ParkingAssignments.Remove(assignment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Parking assignment {AssignmentId} deleted", id);
    }

    private void EnsureCompanyAccess(int companyId)
    {
        if (currentUser.IsCompanyScoped && currentUser.CompanyId != companyId)
        {
            throw new ForbiddenAccessException("You can only access data belonging to your own company.");
        }
    }
}
