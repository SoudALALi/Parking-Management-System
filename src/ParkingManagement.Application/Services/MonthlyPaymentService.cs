using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.Common.Extensions;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Payments;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Application.Services;

public class MonthlyPaymentService(
    IUnitOfWork unitOfWork,
    IMapper mapper,
    ICurrentUserService currentUser,
    ILogger<MonthlyPaymentService> logger) : IMonthlyPaymentService
{
    public async Task<PagedResult<MonthlyPaymentDto>> GetAllAsync(MonthlyPaymentQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.MonthlyPayments.Query();

        if (currentUser.IsCompanyScoped)
        {
            query = query.Where(p => p.CompanyId == currentUser.CompanyId);
        }
        else if (parameters.CompanyId.HasValue)
        {
            query = query.Where(p => p.CompanyId == parameters.CompanyId.Value);
        }

        if (parameters.CarId.HasValue)
        {
            query = query.Where(p => p.CarId == parameters.CarId.Value);
        }

        if (parameters.Status.HasValue)
        {
            query = query.Where(p => p.Status == parameters.Status.Value);
        }

        if (parameters.Year.HasValue)
        {
            query = query.Where(p => p.Month.Year == parameters.Year.Value);
        }

        if (parameters.Month.HasValue)
        {
            query = query.Where(p => p.Month.Month == parameters.Month.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var term = parameters.Search.Trim();
            query = query.Where(p =>
                p.Car.PlateNumber.Contains(term) ||
                p.Company.Name.Contains(term));
        }

        return await query
            .ApplySorting(parameters.SortBy, parameters.SortDirection, p => p.Month)
            .ProjectTo<MonthlyPaymentDto>(mapper.ConfigurationProvider)
            .ToPagedResultAsync(parameters.PageNumber, parameters.PageSize, cancellationToken);
    }

    public async Task<MonthlyPaymentDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var payment = await unitOfWork.MonthlyPayments.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(MonthlyPayment), id);

        EnsureCompanyAccess(payment.CompanyId);

        return await unitOfWork.MonthlyPayments.Query()
            .Where(p => p.Id == id)
            .ProjectTo<MonthlyPaymentDto>(mapper.ConfigurationProvider)
            .FirstAsync(cancellationToken);
    }

    public async Task<MonthlyPaymentDto> CreateAsync(CreateMonthlyPaymentDto dto, CancellationToken cancellationToken = default)
    {
        var car = await unitOfWork.Cars.GetByIdAsync(dto.CarId, cancellationToken)
            ?? throw new NotFoundException(nameof(Car), dto.CarId);

        var month = new DateTime(dto.Year, dto.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        if (await unitOfWork.MonthlyPayments.ExistsForCarAndMonthAsync(dto.CarId, month, cancellationToken: cancellationToken))
        {
            throw new ConflictException(
                $"A payment for car '{car.PlateNumber}' already exists for {month:yyyy-MM}.");
        }

        var company = await unitOfWork.Companies.GetByIdAsync(car.CompanyId, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), car.CompanyId);

        var payment = new MonthlyPayment
        {
            CarId = car.Id,
            CompanyId = company.Id,
            Month = month,
            Amount = company.MonthlyFee > 0 ? company.MonthlyFee : ParkingConstants.MonthlyFeePerCar,
            Status = PaymentStatus.Pending
        };

        await unitOfWork.MonthlyPayments.AddAsync(payment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Monthly payment {PaymentId} created for car {CarId}, month {Month:yyyy-MM}",
            payment.Id, car.Id, month);

        return await GetByIdAsync(payment.Id, cancellationToken);
    }

    public async Task<MonthlyPaymentDto> UpdateAsync(int id, UpdateMonthlyPaymentDto dto, CancellationToken cancellationToken = default)
    {
        var payment = await unitOfWork.MonthlyPayments.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(MonthlyPayment), id);

        payment.Status = dto.Status;
        payment.PaymentDate = dto.Status == PaymentStatus.Paid
            ? dto.PaymentDate ?? DateTime.UtcNow
            : dto.PaymentDate;

        unitOfWork.MonthlyPayments.Update(payment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Monthly payment {PaymentId} updated to status {Status}", id, dto.Status);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var payment = await unitOfWork.MonthlyPayments.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(MonthlyPayment), id);

        if (payment.Status == PaymentStatus.Paid)
        {
            throw new BusinessRuleException("Cannot delete a payment that has already been paid.");
        }

        unitOfWork.MonthlyPayments.Remove(payment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Monthly payment {PaymentId} deleted", id);
    }

    public async Task<MonthlyPaymentDto> MarkAsPaidAsync(int id, CancellationToken cancellationToken = default)
    {
        var payment = await unitOfWork.MonthlyPayments.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(MonthlyPayment), id);

        if (payment.Status == PaymentStatus.Paid)
        {
            throw new BusinessRuleException("This payment has already been paid.");
        }

        payment.Status = PaymentStatus.Paid;
        payment.PaymentDate = DateTime.UtcNow;

        unitOfWork.MonthlyPayments.Update(payment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Monthly payment {PaymentId} marked as paid", id);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<int> GenerateMonthlyPaymentsAsync(GeneratePaymentsDto dto, CancellationToken cancellationToken = default)
    {
        var month = new DateTime(dto.Year, dto.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var carsWithoutPayment = await unitOfWork.Cars.Query()
            .Where(c => c.IsActive)
            .Where(c => !c.MonthlyPayments.Any(p => p.Month == month))
            .Select(c => new { c.Id, c.CompanyId, c.Company.MonthlyFee })
            .ToListAsync(cancellationToken);

        foreach (var car in carsWithoutPayment)
        {
            await unitOfWork.MonthlyPayments.AddAsync(new MonthlyPayment
            {
                CarId = car.Id,
                CompanyId = car.CompanyId,
                Month = month,
                Amount = car.MonthlyFee > 0 ? car.MonthlyFee : ParkingConstants.MonthlyFeePerCar,
                Status = PaymentStatus.Pending
            }, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Generated {Count} monthly payments for {Month:yyyy-MM}",
            carsWithoutPayment.Count, month);

        return carsWithoutPayment.Count;
    }

    private void EnsureCompanyAccess(int companyId)
    {
        if (currentUser.IsCompanyScoped && currentUser.CompanyId != companyId)
        {
            throw new ForbiddenAccessException("You can only access data belonging to your own company.");
        }
    }
}
