
using ECommerceRevision_API.Data;
using ECommerceRevision_API.Repositories;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services;
using ECommerceRevision_API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register Controllers
builder.Services.AddControllers();

// Register OpenAPI
builder.Services.AddOpenApi();

// Configure SQL Server Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Register Category Repository
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();

// Register Product Repository
builder.Services.AddScoped<IProductRepository, ProductRepository>();

// Register Category Service
builder.Services.AddScoped<ICategoryService, CategoryService>();

// Register Product Service
builder.Services.AddScoped<IProductService, ProductService>();

// Configure CORS for Angular Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularApp", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Configure HTTP Request Pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Enable CORS
app.UseCors("AngularApp");

app.UseAuthorization();

// Map API Controllers
app.MapControllers();

app.Run();
