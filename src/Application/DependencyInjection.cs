namespace FinChat.Application;

using FinChat.Application.Interfaces;
using FinChat.Application.Services;
using Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IExpenseService, ExpenseService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IBankConnectionService, BankConnectionService>();
        services.AddScoped<IBankTransactionService, BankTransactionService>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}