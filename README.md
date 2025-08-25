# Waracle Hotel Booking (EF Migrations, No MediatR)

Clean architecture ASP.NET Core 8 API using EF Core (SQL Server), EF **Migrations**, FluentValidation (filter), Serilog, API versioning, Health checks, and NUnit tests. Targets Azure SQL (Entra).

## How to apply migrations to Azure SQL
1. Install EF tools (once): `dotnet tool install --global dotnet-ef`
2. Ensure Development connection string uses **Active Directory Interactive**:
   - `src/Api/appsettings.Development.json`
3. From solution root run:
   ```bash
   dotnet ef database update --project src/Infrastructure --startup-project src/Api
   ```

## Run locally
- Open `Waracle.HotelBooking.sln` in VS 2022+
- Start the **Api** project (applies migrations at startup)
- Swagger: `/swagger`
- Seed: `POST /api/v1/admin/seed`

## Endpoints
- `GET /api/v1/hotels?name=Waracle Inn`
- `GET /api/v1/hotels/{hotelId}/availability?from=YYYY-MM-DD&to=YYYY-MM-DD&guests=N`
- `POST /api/v1/bookings`
- `GET /api/v1/bookings/{reference}`
