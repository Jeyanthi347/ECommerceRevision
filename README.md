# Trendora – Full-Stack E-Commerce Application

Trendora is a full-stack e-commerce web application built using **ASP.NET Core Web API, Angular, Entity Framework Core, and SQL Server**. It provides separate experiences for customers and administrators, with secure authentication, product and category management, shopping cart, checkout, order management, and inventory tracking.

## Features

### Customer Features
- Customer registration and login.
- JWT-based authentication.
- Browse and search products.
- View product details.
- Add products to the shopping cart.
- Update cart quantities and remove items.
- Checkout using Cash on Delivery, UPI, or Card.
- View order history.
- Cancel eligible pending orders.

### Administrator Features
- Secure administrator login and role-based access.
- Dashboard with sales, order, product, and customer summaries.
- Create, update, view, and delete products.
- Manage product categories.
- View inventory information.
- Identify low-stock and out-of-stock products.
- Adjust product stock.
- Manage customer orders and order statuses.

### Security and Reliability
- ASP.NET Core Identity.
- JWT authentication and role-based authorization.
- Global exception handling with Problem Details responses.
- Structured application logging using `ILogger`.
- CORS configuration.
- Server-side DTO validation.
- Customer ownership checks for customer-specific resources.
- Database transactions for checkout and order cancellation.
- Inventory stock consistency checks.

## Technology Stack

| Layer | Technologies |
|---|---|
| Frontend | Angular 22, TypeScript, HTML, CSS, Bootstrap |
| Backend | ASP.NET Core Web API, C# |
| ORM | Entity Framework Core 10 |
| Database | Microsoft SQL Server |
| Authentication | ASP.NET Core Identity, JWT |
| API Documentation | Swagger / OpenAPI |
| Backend Testing | xUnit, Moq, SQLite, WebApplicationFactory |
| Frontend Testing | Vitest, Angular Testing |
| Development Tools | Visual Studio, VS Code, SQL Server Management Studio, Git |

## Project Structure

```text
ECommerceRevision/
│
├── Backend/
│   ├── ECommerceRevision_API/
│   │   ├── Configurations/
│   │   ├── Controllers/
│   │   ├── Data/
│   │   ├── DTOs/
│   │   ├── Exceptions/
│   │   ├── Helpers/
│   │   ├── Middleware/
│   │   ├── Migrations/
│   │   ├── Models/
│   │   ├── Repositories/
│   │   ├── Services/
│   │   ├── appsettings.json
│   │   └── Program.cs
│   │
│   └── ECommerceRevision_Tests/
│       ├── IntegrationTests/
│       └── ServiceTests/
│
├── Frontend/
│   └── ecommerce-revision-ui/
│       └── src/
│           └── app/
│               ├── core/
│               ├── features/
│               │   ├── admin/
│               │   ├── auth/
│               │   ├── cart/
│               │   ├── categories/
│               │   ├── checkout/
│               │   ├── customer/
│               │   ├── home/
│               │   ├── orders/
│               │   └── products/
│               └── shared/
│
└── README.md
```

## Prerequisites

Install the following before running the application:

- .NET 10 SDK
- Node.js and npm
- Angular CLI compatible with Angular 22
- Microsoft SQL Server
- SQL Server Management Studio (SSMS)
- Visual Studio
- Visual Studio Code
- Git

## Getting Started

### 1. Clone the Repository

```bash
git clone https://github.com/Jeyanthi347/ECommerceRevision.git
cd ECommerceRevision
```

### 2. Configure the SQL Server Database

The project uses SQL Server with the database name:

`ECommerceRevisionDB`

Configure the connection string for your local SQL Server instance using .NET User Secrets or an environment-specific configuration source.

For example, from the backend API directory:

```powershell
cd Backend/ECommerceRevision_API

dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_SQL_SERVER_CONNECTION_STRING"
```

Replace the placeholder with your own connection string. Do not commit database passwords or production credentials.

Configure the JWT settings and administrator account through User Secrets:

```powershell
dotnet user-secrets set "Jwt:Key" "YOUR_SECURE_RANDOM_JWT_KEY"
dotnet user-secrets set "Jwt:Issuer" "TrendoraAPI"
dotnet user-secrets set "Jwt:Audience" "TrendoraAngular"
dotnet user-secrets set "Jwt:ExpiryInMinutes" "60"
```

Configure the administrator email, full name, and password using the corresponding `AdminUser` secret keys required by the application.

### 3. Apply Database Migrations

From the repository root:

```powershell
dotnet ef database update --project .\Backend\ECommerceRevision_API\ECommerceRevision_API.csproj
```

If the EF Core command is unavailable, install the EF Core command-line tool:

```powershell
dotnet tool install --global dotnet-ef
```

Use the project's configured SQL Server connection string before applying migrations.

### 4. Run the Backend API

Open a terminal:

```powershell
cd Backend/ECommerceRevision_API

dotnet restore
dotnet build

dotnet run
```

The local API HTTPS endpoint is:

`https://localhost:7190`

Swagger is enabled in the Development environment.

### 5. Run the Angular Frontend

Open another terminal:

```powershell
cd Frontend/ecommerce-revision-ui

npm install
```

Start the Angular development server:

```powershell
ng serve
```

The default local frontend URL is:

`http://localhost:4200`

For the HTTPS development setup, configure a trusted local certificate and run:

```powershell
ng serve --ssl --ssl-cert .\localhost.pem --ssl-key .\localhost-key.pem
```

The Angular API base URL is configured through the environment configuration.

## API Endpoints

The following table lists the main API routes.

| Module | Method | Endpoint |
|---|---|---|
| Authentication | POST | `/api/auth/register` |
| Authentication | POST | `/api/auth/login` |
| Authentication | GET | `/api/auth/me` |
| Products | GET | `/api/products` |
| Products | GET | `/api/products/{id}` |
| Categories | GET | `/api/categories` |
| Cart | GET | `/api/cart` |
| Cart | POST | `/api/cart` |
| Checkout | POST | `/api/orders/checkout` |
| Orders | GET | `/api/orders/my-orders` |
| Orders | PUT | `/api/orders/{id}/cancel` |
| Inventory | GET | `/api/inventory` |
| Inventory | GET | `/api/inventory/low-stock` |
| Inventory | GET | `/api/inventory/out-of-stock` |
| Inventory | PUT | `/api/inventory/{productId}/adjust-stock` |
| Dashboard | GET | `/api/dashboard/summary` |
| Dashboard | GET | `/api/dashboard/statistics/sales` |
| Dashboard | GET | `/api/dashboard/statistics/orders` |

Administrative and customer-specific routes require the appropriate authentication and authorization. Refer to the controllers and Swagger documentation for complete request and response details.

## Database Design

The application uses SQL Server tables for:

- Users and ASP.NET Core Identity.
- Roles and user-role relationships.
- Categories.
- Products.
- Carts and CartItems.
- Orders and OrderItems.
- Payments.
- Inventories.

Database relationships use primary keys, foreign keys, and applicable constraints. Inventory stock is synchronized with product stock.

Checkout and cancellation operations use database transactions to maintain stock and order consistency.

## Testing

### Backend Tests

The backend test project uses xUnit, Moq, SQLite, and ASP.NET Core WebApplicationFactory.

Run all backend tests:

```powershell
dotnet test .\Backend\ECommerceRevision_Tests\ECommerceRevision_Tests.csproj --verbosity minimal
```

**Latest verified result:** 213 passed, 0 failed, 0 skipped.

### Frontend Tests

The Angular application uses Vitest.

Run the frontend test suite:

```powershell
cd Frontend/ecommerce-revision-ui

ng test --watch=false
```

**Latest verified result:** 298 passed across 25 test files.

Generate frontend coverage:

```powershell
ng test --watch=false --coverage
```

### Production Build

Backend:

```powershell
dotnet build .\Backend\ECommerceRevision_API\ECommerceRevision_API.csproj --configuration Release
```

Frontend:

```powershell
cd Frontend/ecommerce-revision-ui

ng build --configuration production
```

The production builds were successfully verified. The Angular build reported bundle and CSS budget warnings, which are non-fatal and can be optimized further.

## Verified Application Workflows

### Customer Workflow

1. Register a new customer.
2. Log in.
3. Browse products.
4. Add a product to the cart.
5. Complete checkout.
6. View order history.
7. Cancel an eligible pending order.
8. Verify inventory stock restoration.

### Administrator Workflow

1. Log in as an administrator.
2. Open the dashboard.
3. Manage categories and products.
4. View inventory.
5. Adjust product stock.
6. View and manage orders.

Both customer and administrator workflows were manually verified during project testing.

## Database Backup

A final SQL Server database backup was created and verified using `RESTORE VERIFYONLY`.

To restore a backup, use SQL Server Management Studio or the SQL Server `RESTORE DATABASE` command with your own backup file path.

Do not commit database backups containing real user data or credentials to the public repository.

## Security Notes

- Keep JWT signing keys private.
- Never commit passwords, connection strings, or production secrets.
- Use User Secrets for local development.
- Configure production HTTPS origins and secure connection strings before deployment.
- Use strong administrator credentials.
- Do not expose real customer or payment information in screenshots or demonstrations.

## Future Improvements

- Payment gateway integration.
- Product image upload and management.
- Email notifications for orders.
- Advanced analytics and reporting.
- Deployment to a cloud hosting platform.
- Performance and bundle-size optimization.

## Author

**Jeyanthi M**

GitHub: https://github.com/Jeyanthi347

## License

This project is intended for educational and portfolio demonstration purposes.
