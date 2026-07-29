# Installation Guide

## 1. Prerequisites

| Requirement | Version | Notes |
|---|---|---|
| .NET SDK | 9.0 or newer | `dotnet --version` to check |
| SQL Server | 2019+ / LocalDB / Express / Docker | any edition works |
| (optional) `dotnet-ef` | 9.x | only needed to manage migrations manually |

### SQL Server via Docker (optional)

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong!Passw0rd" \
  -p 1433:1433 --name sql-parking -d mcr.microsoft.com/mssql/server:2022-latest
```

Then set the connection string to:

```
Server=localhost,1433;Database=ParkingManagementDb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True
```

## 2. Clone & Build

```bash
git clone https://github.com/SoudALALi/Parking-Management-System.git
cd Parking-Management-System
dotnet restore ParkingManagement.sln
dotnet build ParkingManagement.sln
```

The solution builds with **0 warnings / 0 errors**.

## 3. Configure

Edit `src/ParkingManagement.API/appsettings.json`:

- **`ConnectionStrings:DefaultConnection`** — point at your SQL Server.
- **`Jwt:Key`** — replace with your own secret (32+ characters). For local development
  you can also use user secrets:

```bash
cd src/ParkingManagement.API
dotnet user-secrets set "Jwt:Key" "your-own-very-long-random-signing-key"
```

## 4. Database

Nothing to do by default — on startup the API applies the EF Core migrations and
seeds the sample data (roles, users, 6 places / 300 spots, 8 companies,
employees, cars, assignments, payments). Both behaviors are configurable:

```json
"Database": {
  "ApplyMigrationsOnStartup": true,
  "SeedOnStartup": true
}
```

To manage the schema manually instead:

```bash
dotnet tool install --global dotnet-ef --version 9.*
dotnet ef database update \
  --project src/ParkingManagement.Persistence \
  --startup-project src/ParkingManagement.API
```

## 5. Run

```bash
dotnet run --project src/ParkingManagement.API
```

- Swagger UI: `http://localhost:5221/swagger` (port from `launchSettings.json`)
- Structured logs: console + `src/ParkingManagement.API/Logs/parking-management-<date>.log`

## 6. Verify

```bash
# login as the seeded admin
curl -X POST http://localhost:5221/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"userName":"admin","password":"Admin123!"}'

# use the returned accessToken
curl http://localhost:5221/api/dashboard/summary \
  -H "Authorization: Bearer <accessToken>"
```

## 7. Run the Tests

```bash
dotnet test
```

Tests use the EF Core InMemory provider — no database required.

## Troubleshooting

| Symptom | Fix |
|---|---|
| `Cannot open database` / login failures on startup | verify the connection string and that SQL Server is running |
| `The ConnectionString property has not been initialized` | `ConnectionStrings:DefaultConnection` missing for the chosen environment |
| 401 responses in Swagger | click **Authorize** and paste a fresh access token |
| `IDX10503: Signature validation failed` | the `Jwt:Key` changed after tokens were issued — log in again |
| Port already in use | change `applicationUrl` in `src/ParkingManagement.API/Properties/launchSettings.json` |
