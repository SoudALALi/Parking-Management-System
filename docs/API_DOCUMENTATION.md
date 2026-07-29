# API Documentation

Interactive documentation is available at **`/swagger`** while the API is running.
All endpoints (except `api/auth/*`) require a JWT bearer token.

## Response Envelope

Every endpoint returns:

```json
{
  "success": true,
  "message": "Request completed successfully.",
  "data": { },
  "errors": null
}
```

Failures use proper status codes — `400` (validation / business rule), `401`, `403`,
`404`, `409` (duplicates), `500` — with `success: false` and human-readable `message`/`errors`.

## List Endpoint Conventions

Every `GET` collection endpoint supports:

| Parameter | Description |
|---|---|
| `pageNumber` | 1-based page (default 1) |
| `pageSize` | items per page (default 10, max 100) |
| `sortBy` | property name, e.g. `name`, `createdAt` |
| `sortDirection` | `asc` (default) or `desc` |
| `search` | free-text search over the entity's text fields |

Paged responses return `items`, `pageNumber`, `pageSize`, `totalCount`, `totalPages`, `hasPreviousPage`, `hasNextPage`.

## Roles

| Role | Permissions |
|---|---|
| **Admin** | manage everything |
| **Manager** | manage employees, cars, parking assignments, payments; read everything |
| **CompanyUser** | read-only, restricted to their own company's data |

---

## Auth — `api/auth`

| Method | Route | Auth | Description |
|---|---|---|---|
| POST | `/register` | anonymous¹ | Create an account (returns tokens) |
| POST | `/login` | anonymous | Login with username/email + password |
| POST | `/refresh-token` | anonymous | Exchange expired access token + refresh token |

¹ anonymous callers can only register `CompanyUser` accounts (with a `companyId`); creating `Admin`/`Manager` accounts requires an Admin token.

## Companies — `api/companies`

| Method | Route | Roles | Description |
|---|---|---|---|
| GET | `/` | all | List (filter: `isActive`) |
| GET | `/{id}` | all | Get one |
| POST | `/` | Admin | Create |
| PUT | `/{id}` | Admin | Update |
| DELETE | `/{id}` | Admin | Delete (only without employees/cars) |

## Employees — `api/employees`

| Method | Route | Roles | Description |
|---|---|---|---|
| GET | `/` | all | List (filters: `companyId`, `gender`, `shiftType`, `isActive`, `hasCar`) |
| GET | `/{id}` | all | Get one |
| POST | `/` | Admin, Manager | Create (unique email) |
| PUT | `/{id}` | Admin, Manager | Update |
| DELETE | `/{id}` | Admin, Manager | Delete (only without an assigned car) |

## Cars — `api/cars`

| Method | Route | Roles | Description |
|---|---|---|---|
| GET | `/` | all | List (filters: `companyId`, `employeeId`, `isActive`, `year`) |
| GET | `/{id}` | all | Get one (includes `isCurrentlyParked`) |
| POST | `/` | Admin, Manager | Create (unique plate; employee must be car-less and same company) |
| PUT | `/{id}` | Admin, Manager | Update / reassign employee |
| DELETE | `/{id}` | Admin, Manager | Delete (only without history; otherwise deactivate) |

## Parking Places — `api/parking-places`

| Method | Route | Roles | Description |
|---|---|---|---|
| GET | `/` | all | List with occupancy stats |
| GET | `/{id}` | all | Get one |
| POST | `/` | Admin | Create (auto-creates spots up to capacity) |
| PUT | `/{id}` | Admin | Update (adjusts spots to capacity) |
| DELETE | `/{id}` | Admin | Delete (only without parking history) |

## Parking Spots — `api/parking-spots`

| Method | Route | Roles | Description |
|---|---|---|---|
| GET | `/` | all | List (filters: `parkingPlaceId`, `isOccupied`) |
| GET | `/{id}` | all | Get one (includes current plate if occupied) |
| POST | `/` | Admin | Create (within capacity, unique number per place) |
| PUT | `/{id}` | Admin | Rename spot number |
| DELETE | `/{id}` | Admin | Delete (free spots without history only) |

## Parking Assignments — `api/parking-assignments`

| Method | Route | Roles | Description |
|---|---|---|---|
| GET | `/` | all | Parking history (filters: `carId`, `parkingSpotId`, `parkingPlaceId`, `status`, `fromDate`, `toDate`) |
| GET | `/{id}` | all | Get one |
| POST | `/` | Admin, Manager | Park a car — body `{ "carId": 1, "parkingSpotId": null }`; omit the spot for auto-assignment |
| POST | `/{id}/release` | Admin, Manager | Release the car, free the spot |
| DELETE | `/{id}` | Admin, Manager | Delete a released history record |

Business rules enforced: one active assignment per car, one active car per spot,
rejection when the parking is full.

## Monthly Payments — `api/monthly-payments`

| Method | Route | Roles | Description |
|---|---|---|---|
| GET | `/` | all | List (filters: `companyId`, `carId`, `status`, `year`, `month`) |
| GET | `/{id}` | all | Get one |
| POST | `/` | Admin, Manager | Create for a car + month (unique per car/month, $20) |
| POST | `/generate` | Admin, Manager | Generate charges for **all** active cars for `{ "year": 2026, "month": 7 }` |
| POST | `/{id}/pay` | Admin, Manager | Mark as paid |
| PUT | `/{id}` | Admin, Manager | Update status (`Pending`/`Paid`/`Overdue`) |
| DELETE | `/{id}` | Admin, Manager | Delete (unpaid records only) |

## Users — `api/users` (Admin only)

CRUD over accounts: `GET /`, `GET /{id}`, `POST /`, `PUT /{id}`, `DELETE /{id}`.
Supports filters `role`, `companyId`, `isActive`. Roles are assigned via the
`roles` array; the last Admin account cannot be deleted.

## Roles — `api/roles` (Admin only)

CRUD over roles: `GET /`, `GET /{id}`, `POST /`, `PUT /{id}`, `DELETE /{id}`.
Built-in roles (`Admin`, `Manager`, `CompanyUser`) cannot be renamed or deleted;
roles in use cannot be deleted.

## Dashboard — `api/dashboard`

| Route | Description |
|---|---|
| `/summary` | totals (companies, employees, cars, places, spots), available/occupied spots, occupancy %, current-month revenue, pending/paid payment counts and amounts |
| `/cars-per-company` | car count per company |
| `/employees-per-company` | employee count per company |
| `/parking-utilization` | per-place spots, occupancy and utilization % |

## Reports — `api/reports`

| Route | Description |
|---|---|
| `/company-monthly-payments/{companyId}?year=` | per-month billed/paid/pending/overdue for a company |
| `/parking-occupancy` | current occupancy snapshot, overall + per place |
| `/daily-parking?date=` | cars parked/released on a day with full entries |
| `/car-parking-history/{carId}` | complete history with durations |
| `/employee-parking/{employeeId}` | history through the employee's car |
| `/parking-place-utilization` | capacity, occupancy and all-time assignment counts per place |
| `/monthly-revenue?year=` | per-month revenue: billed, collected, outstanding |

CompanyUser callers automatically get company-scoped results on payments,
assignments and revenue reports.
