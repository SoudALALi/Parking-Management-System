using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Auth;
using ParkingManagement.Application.DTOs.Users;

namespace ParkingManagement.Application.Interfaces.Services;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default);

    Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);

    Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default);
}

public interface IUserService
{
    Task<PagedResult<UserDto>> GetAllAsync(UserQueryParameters parameters, CancellationToken cancellationToken = default);

    Task<UserDto> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<UserDto> CreateAsync(CreateUserDto dto, CancellationToken cancellationToken = default);

    Task<UserDto> UpdateAsync(string id, UpdateUserDto dto, CancellationToken cancellationToken = default);

    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}

public interface IRoleService
{
    Task<IReadOnlyCollection<RoleDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<RoleDto> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<RoleDto> CreateAsync(CreateRoleDto dto, CancellationToken cancellationToken = default);

    Task<RoleDto> UpdateAsync(string id, UpdateRoleDto dto, CancellationToken cancellationToken = default);

    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}
