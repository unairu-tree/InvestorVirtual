# 🚀 InvestorVirtual

> Hobby-styled learning based web application for stock market investment concepts, built with ASP.NET Core MVC and Entity Framework Core.

![.NET Version](https://img.shields.io/badge/.NET-10.0-purple)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-10.0-blue)
![License](https://img.shields.io/badge/license-Apache_2.0-green)

---

## 📋 Table of Contents

- [About the Project](#about-the-project)
- [Technologies Used](#technologies-used)
- [Prerequisites](#prerequisites)
- [Getting Started](#getting-started)
- [Architecture & Layers](#architecture--layers)
- [Project Structure](#project-structure)
- [Design Decisions](#design-decisions)
- [Features](#features)
- [Services, Validations, Seeding & Test Coverage](#services-validations-seeding--test-coverage)
- [Usage](#usage)
- [Database Setup](#database-setup)
- [Configuration](#configuration)
- [License](#license)
- [Contact](#contact)

---

## 📖 About the Project

`InvestorVirtual` is a learning-oriented web application centered around stock market investment concepts. It helps users explore stocks, inspect market events and price history, practice buying and selling with virtual currency, and learn financial terminology through a layered ASP.NET Core MVC architecture backed by Entity Framework Core.

---

## 🎬 Demo

> **Walkthrough Video (3–7 min):** Watch the full feature demonstration on [YouTube](https://youtu.be/0IAOzA3yAsU).

---

## 🛠️ Technologies Used

| Technology                  | Version  | Purpose                                                                      |
|-----------------------------|----------|------------------------------------------------------------------------------|
| .NET SDK                    | 10.0     | Framework                                                                    |
| ASP.NET Core MVC            | 10.0     | Web framework                                                                |
| Entity Framework Core       | 10.0     | ORM / Database access                                                        |
| LocalDB                     | -        | Database                                                                     |
| Bootstrap                   | 5.3      | Frontend styling                                                             |
| Razor Pages / Views         | -        | Server-side HTML rendering                                                   |
| Visual Studio               | 2026     | IDE                                                                          |
| Git (integrated in VS)      | -        | Version control                                                              |
| GitHub                      | -        | Repository hosting                                                           |
| C#                          | 14.0     | Programming language                                                         |
| JavaScript                  | -        | Client-side scripting                                                        |
| HTML                        | -        | Markup language                                                              |
| CSS                         | -        | Styling language                                                             |
| Gemini AI                   | Gemini 3 | For CSS, JS, HTML, Data seeding, Company description summary                 |
| Copilot                     | -        | For inline suggestions and unit tests                                        |
| Yahoo Finance               | -        | For stock data and company information                                       |
| Grammarly Character Counter | -        | For checking character count in text                                         |
| CorelDraw                   | X7       | For company logo svg creation                                                |
| Blazor                      | -        | Stateful interactive quiz UI, step history, and instrument match scoring     |
| SignalR                     | -        | Real-time event transport and live UI updates over Blazor Server circuits    |

---

## ✅ Prerequisites

Make sure you have the following installed before running the project:

- [.NET SDK 10.0+](https://dotnet.microsoft.com/download)
- [Visual Studio 2026](https://visualstudio.microsoft.com/)
- [SQL Server](https://www.microsoft.com/en-us/sql-server) or LocalDb (Data storage module from Visual Studio)/SQLite (if used)
- [Git](https://git-scm.com/) or use integrated Git in Visual Studio

---

## 🚀 Getting Started

Follow the steps below to run **InvestorVirtual** locally. Keep the environment set to **`Development`** so `appsettings.Development.json` loads your relaxed local password policy and seeds the default admin account (`UserSeed:AdministratorAccount`).

> **Note for Reviewers:** Stay in the **`Development`** environment (`ASPNETCORE_ENVIRONMENT=Development`). Running in another environment skips `appsettings.Development.json` and may fail admin seeding or enforce stricter password rules.

### 1. Clone the repository

Clone the repository and open the solution:

```bash
git clone https://github.com/unairu-tree/InvestorVirtual.git
cd InvestorVirtual
```

Alternatively, download and extract the ZIP archive from GitHub, then open InvestorVirtual.slnx.

### 2. Restore dependencies

Run this if Visual Studio does not restore packages automatically on load:

```bash
dotnet restore
```

### 3. Apply database migrations

Apply the latest Entity Framework Core migrations to create and update the database:

```bash
dotnet ef database update
```

Or run Update-Database in Visual Studio's Package Manager Console:

Startup project: InvestorVirtual
Package Manager default project: InvestorVirtual.Data

### 4. Run the application

Start the app using the Development profile (which is the default in launchSettings.json):

```bash
dotnet run
```

Or in Visual Studio, make sure the Development profile is selected and press F5 (with debugger) or Ctrl + F5 (without debugger).

---

## 🏗️ Architecture & Layers

'InvestorVirtual' is organized into distinct layers using ASP.NET Core's built-in dependency injection container:

### Presentation Layer (InvestorVirtual Web App):
- Contains MVC controllers, Razor views and partial views (such as reusable confirmation modals and custom status-code error pages), view models, ASP.NET Identity integration, and MVC Areas (including administration). Controllers delegate business logic to service interfaces.

### Service & DTO Layer (InvestorVirtual.Services.Core & InvestorVirtual.Services.Core.Data):
- Encapsulates business rules across InvestmentService, AdministratorService, LearningService, HomeService, and TermCategoryService, using request/response DTOs and repository contracts.

### Data Layer (InvestorVirtual.Data & InvestorVirtual.Data.Models):
- Manages EF Core entity models, ApplicationDbContext, repository implementations, seeding configurations, and migrations against SQL Server / LocalDB.

### Shared / Cross-Cutting Layer (InvestorVirtual.GCommon):
- Holds shared simulation and pagination constants, enum display extensions, and common validation helpers.

### Testing Layer (InvestorVirtual.Services.Tests & InvestorVirtual.Controllers.Tests):
- Tests service and controller behavior in isolation using NUnit, Moq, and queryable test helpers.

---

## 📁 Project Structure

```
InvestorVirtual/
│
├── 📂 Data
|   ├── Data
|   |   ├── Configuration/                # Data model seeding configuration
|   |   ├── Migrations/                   # EF Core migrations
|   |   ├── Repository/                   # EF Core repositories
|   |   └── ApplicationDbContext.cs       # EF Core DbContext
|   ├── Data.Common                       
|   |   └── Models/                       # Common entity models
|   └── Data.Models                       
|   |   ├── Enums/                        # Enums for entity models
|   |   ├── Analysis.cs                   # Entity model
|   |   ├── Event.cs                      # Entity model
|   |   ├── LearningTerm.cs               # Entity model
|   |   ├── News.cs                       # Entity model
|   |   ├── Portfolio.cs                  # Entity model
|   |   ├── PortfolioHoldingsHistory.cs   # Entity model
|   |   ├── PortfolioStock.cs             # Entity model
|   |   ├── Price.cs                      # Entity model
|   |   ├── Stock.cs                      # Entity model
|   |   └── Transaction.cs                # Entity model
├── 📂 Services
|   ├── AutoMapping
|   ├── Common
|   ├── Core
|   |   ├── Contracts/                    # Interfaces for services
|   |   ├── AdministratorService.cs       # Business logic service
|   |   ├── HomeService.cs                # Business logic service
|   |   ├── InvestmentService.cs          # Business logic service
|   |   ├── LearningService.cs            # Business logic service
|   |   └── TermCategoryService.cs        # Business logic service
|   └── Core.Data                         
|   |   ├── Administrator/                # DTO models
|   |   ├── Investment/                   # DTO models
|   |   └── Learning/                     # DTO models
├── 📂 Tests                              
├── 📂 Web                                
|   ├── Web                               
|   |   ├── wwwroot/                      # Static files (CSS, JS, images)
|   |   ├── Areas/                        # Identity
|   |   ├── Components/                   # Blazor components for quiz
|   |   ├── Controllers/                  # MVC Controllers
|   |   ├── ViewModels/                   # ViewModels
|   |   ├── Views/                        # Razor Views (.cshtml)
|   |   ├── appsettings.json              # App configuration
|   |   ├── Program.cs                    # App setup and starting
|   ├── Web.Infrastructure                
|   └── Web.ViewModels                    
└── GCommon                               
    ├── Extensions/                       # Extension methods
    ├── ApplicationConstants.cs           # Application-wide constants
    └── EntityValidation.cs               # Entity validation attributes
```

---

## 🧠 Design Decisions

### Per-User Simulation State (Portfolio.Day):
- Simulation day progress is stored per user portfolio rather than in a shared global table so each user's day advancement, market event progression, transactions, and resets remain isolated.

### Immediate Session & Role Enforcement via IMemoryCache:
- User deletions (DeletedUser_<userId>) and role reassignments (ReassignedUser_<userId>) are recorded in IMemoryCache with a 30-minute expiration and checked during cookie validation so deleted users are signed out and role updates apply without manual relogin.

### Soft-Delete & Recovery:
- Stocks (along with related events) and learning terms support soft-deletion and recovery so items can be delisted/archived or restored cleanly.

### Atomic Trade Execution:
- Buy and sell operations run inside database transactions with balance/share checks and rollback handling if an error occurs.

### Reusable UI & Custom Error Pages:
- Shared UI components (such as the reusable two-step delete confirmation modal) reduce duplication across admin views, while a dedicated error handler maps HTTP status codes (400, 401, 403, 404, 500) to custom views with NoStore response caching.

---

## ✨ Features

- [x] User registration and login (ASP.NET Identity)
- [x] CRUD operations for [LearningTerm.cs]
- [x] RESTful API endpoints
- [x] Input validation (server-side & client-side)
- [x] Responsive UI with Bootstrap
- [x] Theme changing, including pallets and light/dark mode
- [x] Interactive investing with virtual currency
- [x] Day cycle simulation for stock market
- [x] Role specific actions and management (ASP.NET Identity and Areas)
- [x] Charts for visualizing stock data (custom made without Chart.JS)
- [x] Interactive single-page quiz to help users find which kind of investor they are (using Blazor)
- [x] Real-time event transport and live UI diff updates without full page reloads during the Blazor-based quiz (using SignalR)

---

## ⚙️ Services, Validations, Seeding & Test Coverage

### Core Services
**InvestmentService:**
- Manages asset lookups/filtering, day-scoped market events and bullish/bearish checks, watchlists, portfolio creation and valuation metrics, atomic buy/sell trades, and per-portfolio simulation day status, advance, and reset.

**AdministratorService:**
- Provides platform analytics, user/role listings and role assignment (with self-demotion/self-deletion guards), cache-backed session/role invalidation, and asset listing, delisting, recovery, and permanent deletion.

**LearningService & TermCategoryService:**
- Handle paginated learning term queries, duplicate/edit checks, soft-delete recovery on re-creation, and category dropdown projections.

**HomeService:**
- Provides showcased assets for the home page.

### Validation, Seeding & Testing
**Validation & Security:**
- Combines model/form validation, service guard checks, database constraints, Razor HTML encoding, anti-forgery tokens, and parameterized EF Core queries.

**Seeding:**
- Reference and sample data (assets, events/prices, learning terms, and configurations) are seeded through EF Core configurations and migrations (dotnet ef database update).

**Unit Tests & Coverage:**
- Service and controller tests are written with NUnit and Moq across InvestorVirtual.Services.Tests and InvestorVirtual.Controllers.Tests, reaching roughly 84–92% line coverage and 87–100% block coverage across core service assemblies (exceeding the 65% service logic requirement).

---

## 💻 Usage

```
1. Navigate to /Register to create an account.
```
![InvestorVirtual Register](docs/register.png)

```
2. Log in at /Login.
3. Navigate around the site.
```
![InvestorVirtual Home](docs/home.png)

```
4. Test CRUD operations in 'Learning'. (CRUD operations require Administrator or Moderator role - Use seeded admin account)
```
![InvestorVirtual Learning](docs/learning.png)

```
5. Optional: Navigate around the app while logged out to test the usage of '[Authorize]'.
6. Navigate to 'Assets' to view current assets and test filtering, sorting and search.
```
![InvestorVirtual Assets](docs/assets.png)

```
7. Click on any of the cards to open the details page of the asset.
```
![InvestorVirtual Details](docs/details.png)

```
8. Use 'Buy/Sell' buttons or 'Add to Watchlist' functionality.
9. Navigate to your 'Portfolio' to view your investments.
```
![InvestorVirtual Portfolio](docs/portfolio.png)

```
10. Use the provided admin profile to navigate to the 'Dashboard'
```
![InvestorVirtual Dashboard](docs/dashboard.png)

```
11. Take a quiz to find out which investing instrument is best for you.
```
![InvestorVirtual Quiz](docs/quiz.png)


---

## 🗄️ Database Setup

The project uses **Entity Framework Core** with a Code-First approach.

Connection string is configured in `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=InvestorVirtualDB;Integrated Security=True;TrustServerCertificate=True"
}
```

To create and seed the database:

```bash
dotnet ef database update
```

Or "Update-Database" in the Package Manager Console in Visual Studio.
(Make sure that "InvestorVirtual" is selected as solution startup project while "InvestorVirtual.Data" is selected as the default package manager project)

---

## ⚙️ Configuration

Key settings in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=InvestorVirtualDB;Integrated Security=True;TrustServerCertificate=True"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Identity": {
    "Password": {
      "RequireDigit": true,
      "RequiredLength": 10,
      "RequiredUniqueChars": 5,
      "RequireNonAlphanumeric": true,
      "RequireUppercase": true,
      "RequireLowercase": true
    },
    "Lockout": {
      "DefaultLockoutTimeSpan": "00:10:00",
      "MaxFailedAccessAttempts": 3,
      "AllowedForNewUsers": true
    },
    "User": {
      "RequireUniqueEmail": true
    },
    "SignIn": {
      "RequireConfirmedAccount": true,
      "RequireConfirmedEmail": true,
      "RequireConfirmedPhoneNumber": true
    }
  }
}
```

---

## ⚠️ Known Limitations & Testing Notes
- **Browser Auto-Translation on Dynamic Quiz UI:** When browser-level page translation (e.g., translating English to Bulgarian) is active on the Blazor Server quiz, underlying state and DOM updates still occur, but translated text nodes may remain visually stuck on the initial question until translation is disabled.

---

## 📄 License

This project is licensed under the **Apache 2.0 License**. See the [LICENSE](LICENSE) file for details.

---

## 📬 Contact

**Unairu** – [@unairu-tree](https://github.com/unairu-tree)

Project Link: [https://github.com/unairu-tree/InvestorVirtual](https://github.com/unairu-tree/InvestorVirtual)

---