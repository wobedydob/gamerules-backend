# 🎲 Speluitleg — Backend

A .NET 8 API serving simplified board/card game rules for games.wuppo.dev.

## 🛠️ Tech Stack

- **.NET 8** / **ASP.NET Core** Web API (controller-based)
- **Entity Framework Core** with code-first migrations
- **MySQL** via Pomelo.EntityFrameworkCore.MySql
- **ASP.NET Core Identity** + **JWT Bearer** authentication (roles: `Admin`, `Editor`)
- **FluentValidation** for request validation
- **Swagger / OpenAPI** for docs

## 📁 Structure

```
GameRules.Api/
├── Controllers/     # AuthController, GamesController
├── Data/            # ApplicationDbContext, DbSeeder, Migrations
├── DTOs/            # Auth + Game read/write records
├── Middleware/      # ExceptionMiddleware
├── Models/          # Game, Section, Item, ApplicationUser, AppRoles
├── Services/        # SlugGenerator, Auth/TokenService
├── Validators/      # FluentValidation validators
└── Program.cs
```

**Domain model:** `Game → Section (ordered) → Item (ordered)`. A section can hold a
freeform markdown `Body` and/or a list of items (each a `Title` + markdown `Body`),
which covers both card lists and general rules.

## 🚀 Getting Started

Prerequisites: **.NET 8 SDK**, **MySQL 8+**.

1. Create a database and user (or reuse the dev defaults):

   ```sql
   CREATE DATABASE gamerules CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
   CREATE USER 'gamerules'@'localhost' IDENTIFIED BY 'gamerules';
   GRANT ALL PRIVILEGES ON gamerules.* TO 'gamerules'@'localhost';
   ```

2. Create your local dev settings from the template (this file is gitignored — it
   holds secrets and is not committed):

   ```bash
   cp GameRules.Api/appsettings.Development.example.json GameRules.Api/appsettings.Development.json
   ```

   Then fill in the connection string, a JWT secret (≥32 chars), and the optional
   `Seed` admin account.

3. Run — migrations are applied and sample data is seeded automatically on startup:

   ```bash
   cd GameRules.Api
   dotnet run
   ```

The API listens on **http://localhost:5080**. Swagger UI: http://localhost:5080/swagger

Default seeded admin (dev only): `admin@wuppo.dev` / `Admin123!`.

## 🔐 Auth & permissions

- Public **read** endpoints: `GET /api/games`, `GET /api/games/{slug}`.
- Any registered user (role `Editor`) can **create/update** games.
- Delete requires being the creator **or** an `Admin`.
- Send the JWT as `Authorization: Bearer <token>`.

## 🗄️ Migrations

```bash
dotnet ef migrations add <Name>
dotnet ef database update
```
