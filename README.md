# Parking Management System — Backend

A production-ready **ASP.NET Core 9 Web API** for managing company parking: companies, employees, cars, parking places/spots, parking assignments (with full history), monthly payments, dashboards and reports — secured with JWT authentication and role-based authorization.

## Business Domain

- **6 parking places** × **50 spots** each = **300 total parking spots**
- **8 companies**, each paying **$20 per car per month**
- Each company has **20–30 employees**; an employee may have **one assigned car**
- A car occupies **at most one spot**, a spot holds **at most one car**
- Complete **parking history** and **monthly payment history** are maintained

## Technology Stack

| Concern | Technology |
|---|---|
| Framework | ASP.NET Core 9 Web API (C#) |
| Database | SQL Server + Entity Framework Core 9 (Code First, migrations) |
| Architecture | Clean Architecture + Repository Pattern + Unit of Work |
| Mapping | AutoMapper |
| Validation | FluentValidation |
| AuthN/AuthZ | ASP.NET Core Identity + JWT (access + refresh tokens), roles |
| Documentation | Swagger / OpenAPI (with XML comments) |
| Logging | Serilog (console + rolling file) |
| Testing | xUnit + Moq + EF Core InMemory (67 tests) |

## Solution Structure

```
ParkingManagement.sln
├── src/
│   ├── ParkingManagement.Domain          # Entities, enums, constants (no dependencies)
│   ├── ParkingManagement.Application     # DTOs, interfaces, services, validators, mapping
│   ├── ParkingManagement.Persistence     # DbContext, configurations, repositories, migrations, seeding
│   ├── ParkingManagement.Infrastructure  # JWT tokens, Identity-based auth/user/role services
│   └── ParkingManagement.API             # Controllers, middleware, Swagger, Serilog, DI wiring
└── tests/
    └── ParkingManagement.Tests           # xUnit tests (services, repositories, validators, controllers)
```

Dependency flow: `API → Infrastructure → Persistence → Application → Domain`.

## Getting Started

### Prerequisites

- [.NET SDK 9.0+](https://dotnet.microsoft.com/download) (builds and runs on newer SDKs too)
- SQL Server (LocalDB, Express, full, or a Docker container)

### Run

```bash
# 1. Restore & build
dotnet build ParkingManagement.sln

# 2. (Optional) point at your SQL Server — edit
#    src/ParkingManagement.API/appsettings.json → ConnectionStrings:DefaultConnection

# 3. Run the API — migrations are applied and sample data is seeded automatically
dotnet run --project src/ParkingManagement.API
```

Open **`/swagger`** for the interactive API documentation.

On first start the application automatically:

1. Applies the EF Core migrations (creates the database).
2. Seeds 6 parking places with 300 spots, 8 companies, 20–30 employees per company,
   cars for ~70% of employees, sample parking assignments (history + active) and
   three months of payment records.
3. Creates the roles and default users below.

### Default Users

| Username | Password | Role | Access |
|---|---|---|---|
| `admin` | `Admin123!` | Admin | Everything |
| `manager` | `Manager123!` | Manager | Employees, cars, parking assignments, payments |
| `companyuser` | `Company123!` | CompanyUser | Read-only, own company's data only |

> ⚠️ Change these credentials and the `Jwt:Key` before deploying anywhere public.

### Authenticate in Swagger

1. `POST /api/auth/login` with a default user.
2. Click **Authorize** and paste the `accessToken`.
3. Use `POST /api/auth/refresh-token` when the access token expires.

## API Surface (summary)

| Area | Base Route | Notes |
|---|---|---|
| Auth | `api/auth` | register, login, refresh-token |
| Companies | `api/companies` | CRUD (writes: Admin) |
| Employees | `api/employees` | CRUD (writes: Admin/Manager) |
| Cars | `api/cars` | CRUD (writes: Admin/Manager) |
| Parking places | `api/parking-places` | CRUD (writes: Admin), auto-creates spots |
| Parking spots | `api/parking-spots` | CRUD (writes: Admin) |
| Parking assignments | `api/parking-assignments` | park / `{id}/release` / history |
| Monthly payments | `api/monthly-payments` | CRUD, `generate`, `{id}/pay` |
| Users | `api/users` | CRUD (Admin) |
| Roles | `api/roles` | CRUD (Admin) |
| Dashboard | `api/dashboard` | summary, cars/employees per company, utilization |
| Reports | `api/reports` | payments, occupancy, daily, car/employee history, revenue |

All list endpoints support **pagination** (`pageNumber`, `pageSize`), **sorting** (`sortBy`, `sortDirection`), **searching** (`search`) and entity-specific **filters**. Every response uses a consistent envelope:

```json
{ "success": true, "message": "...", "data": { }, "errors": null }
```

See [docs/API_DOCUMENTATION.md](docs/API_DOCUMENTATION.md) for the full endpoint reference and [docs/INSTALLATION.md](docs/INSTALLATION.md) for detailed setup.

## Enforced Business Rules

- No duplicate car plate numbers, employee emails, or company names
- One active parking assignment per car and per spot (service checks + filtered unique indexes in SQL Server)
- Parking is rejected when no free spot exists; releasing frees the spot and closes the history record
- One payment record per car per month (unique index), $20 monthly fee per car
- An employee can hold only one car; car and employee must belong to the same company
- Deletes are guarded: entities with history or dependents must be deactivated instead
- CompanyUser accounts only ever see data belonging to their own company

## Testing

```bash
dotnet test
```

67 tests cover services (business rules), repositories, validators and controllers using the EF Core InMemory provider and Moq.

## Configuration Reference

| Setting | Purpose | Default |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection | LocalDB |
| `Database:ApplyMigrationsOnStartup` | Auto-migrate on boot | `true` |
| `Database:SeedOnStartup` | Seed sample data on boot | `true` |
| `Jwt:Key` | HMAC-SHA256 signing key (≥ 32 chars) | placeholder — change it |
| `Jwt:AccessTokenExpirationMinutes` | Access token lifetime | `60` |
| `Jwt:RefreshTokenExpirationDays` | Refresh token lifetime | `7` |
| `Serilog` | Log sinks/levels | console + rolling file in `Logs/` |
