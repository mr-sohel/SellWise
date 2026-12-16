using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;
using SellWise.Application.Contracts;
using SellWise.Application.Contracts.Repositories;
using SellWise.Infrastructure.Data;
using SellWise.Infrastructure.Data.Repositories;
using SellWise.Infrastructure.Identity;

namespace SellWise.Infrastructure.Extensions;

public static class DependencyInjections {
    public static void AddDependency(this IServiceCollection services) {
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<IStoreRepository, StoreRepository>();
        services.AddScoped<IStockMovementRepository, StockMovementRepository>();

        services.AddScoped<IApplicationUnitOfWork, ApplicationUnitOfWork>();

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IDashboardReader, DashboardReader>();
        services.AddScoped<ISalesReportReader, AdoNetSalesReportReader>();
        services.AddScoped<IProfitReportReader, ProfitReportReader>();
        services.AddScoped<ISalesReportPdfGenerator, QuestPdfSalesReportGenerator>();
        services.AddScoped<DemoSeeder>();

        QuestPDF.Settings.License = LicenseType.Community;
    }
}
