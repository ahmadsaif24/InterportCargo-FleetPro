using InterportCargo.Application.Interfaces;
using InterportCargo.Application.Services;
using InterportCargo.Application.Utils;
using InterportCargo.BusinessLogic.Services;
using InterportCargo.DataAccess.Data;
using InterportCargo.DataAccess.Interfaces;
using InterportCargo.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddDbContext<InterportCargoDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ICustomerRepository, EFCustomerRepository>();
builder.Services.AddScoped<IQuotationRepository, EFQuotationRepository>();
builder.Services.AddScoped<IQuotationRequestRepository, EFQuotationRequestRepository>();
builder.Services.AddScoped<DiscountSuggestionService>();

if (builder.Environment.IsDevelopment())                                                                                                                                     
    builder.Services.AddSingleton<IEmployeeKeyGenerator, PlainEmployeeKeyGenerator>();                    
else                                                                                                                                                                         
    builder.Services.AddSingleton<IEmployeeKeyGenerator, EmployeeKeyGenerator>();

builder.Services.AddHttpClient<IEmployeeIdentityService, HrApiEmployeeIdentityService>();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<InterportCargoDbContext>();
    await QuotationSeeder.SeedDevDataAsync(db);
    await QuotationRequestSeeder.SeedDevDataAsync(db);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.UseSession();

app.MapRazorPages();

app.Run();
