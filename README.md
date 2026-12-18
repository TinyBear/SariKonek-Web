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

## Store QR Code Workflow

- Store owners can display and download a QR code generated from their store's permanent QR identifier.
- Customers can open the QR scanning page and scan using a supported browser camera.
- Customers can also upload an image containing a SariKonek store QR code or enter the store identifier manually.
- A valid code resolves to an active store and redirects authenticated customers to that store's product catalog.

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