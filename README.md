# SariKonek

**SariKonek – ASP.NET Core MVC Web Application**

SariKonek is a web-based application designed to connect customers with local stores, allowing customers to discover stores, browse products, and place orders while store owners manage their inventories and incoming orders.

## Technology Stack

- ASP.NET Core MVC (.NET 10)
- C#
- Entity Framework Core 10
- Microsoft SQL Server 2025 Express
- ASP.NET Core Identity
- Cookie Authentication
- Razor Views
- Bootstrap
- NUnit
- Git and GitHub

## Core User Roles

- **Customer:** Discover stores, browse products, manage shopping carts, and place orders.
- **Store Owner:** Manage store information, products, inventory, and incoming orders.

## Architecture

The application follows the Model-View-Controller (MVC) architectural pattern.

- Models: Application data and domain entities.
- Views: Razor-based user interface.
- Controllers: Request handling and application workflows.
- Services: Business logic and application operations.
- Data: Entity Framework Core database context and configuration.

## Repository Structure

```text
SariKonek-Web/
├── SariKonek.sln
├── SariKonek.Web/
├── SariKonek.Tests/
├── docs/
├── .gitignore
└── README.md