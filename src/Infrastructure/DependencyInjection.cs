namespace FinChat.Infrastructure;

using FinChat.Application.Interfaces;
using FinChat.Domain.Interfaces;
using FinChat.Infrastructure.Persistence;
using FinChat.Infrastructure.Persistence.Repositories;
using FinChat.Infrastructure.Pluggy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não encontrada.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IExpenseRepository, ExpenseRepository>();
        services.AddScoped<IBankConnectionRepository, BankConnectionRepository>();
        services.AddScoped<IBankTransactionRepository, BankTransactionRepository>();

        services.AddOptions<PluggyOptions>()
            .Bind(configuration.GetSection(PluggyOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ClientId) && !string.IsNullOrWhiteSpace(o.ClientSecret),
                "As credenciais da Pluggy ('Pluggy:ClientId' e 'Pluggy:ClientSecret') não foram configuradas. Use 'dotnet user-secrets' em desenvolvimento.")
            .ValidateOnStart();

        services.AddHttpClient<IPluggyClient, PluggyClient>();

        return services;
    }
}
