using System;
using FluentValidation;
using GraphQL;
using GraphQL.MicrosoftDI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtoCommerce.CoreModule.Core.Conditions;
using VirtoCommerce.Loyalty.Core;
using VirtoCommerce.Loyalty.Core.Models;
using VirtoCommerce.Loyalty.Core.Models.Missions;
using VirtoCommerce.Loyalty.Core.Services;
using VirtoCommerce.Loyalty.Data.BackgroundJobs;
using VirtoCommerce.Loyalty.Data.Handlers;
using VirtoCommerce.Loyalty.Data.MySql;
using VirtoCommerce.Loyalty.Data.PostgreSql;
using VirtoCommerce.Loyalty.Data.Provider;
using VirtoCommerce.Loyalty.Data.Repositories;
using VirtoCommerce.Loyalty.Data.Services;
using VirtoCommerce.Loyalty.Data.Services.Tiers;
using VirtoCommerce.Loyalty.Data.SqlServer;
using VirtoCommerce.Loyalty.ExperienceApi;
using VirtoCommerce.Loyalty.ExperienceApi.Authorization;
using VirtoCommerce.Loyalty.ExperienceApi.TypeHooks;
using VirtoCommerce.Loyalty.Data.Validators;
using VirtoCommerce.Loyalty.ExperienceApi.Validators;
using VirtoCommerce.OrdersModule.Core.Events;
using VirtoCommerce.PaymentModule.Core.Services;
using VirtoCommerce.Platform.Core.Common;
using VirtoCommerce.Platform.Core.Events;
using VirtoCommerce.Platform.Core.Jobs;
using VirtoCommerce.Platform.Core.Modularity;
using VirtoCommerce.Platform.Core.Security;
using VirtoCommerce.Platform.Core.Security.Events;
using VirtoCommerce.Platform.Core.Settings;
using VirtoCommerce.Platform.Data.MySql.Extensions;
using VirtoCommerce.Platform.Data.PostgreSql.Extensions;
using VirtoCommerce.Platform.Data.SqlServer.Extensions;
using VirtoCommerce.StoreModule.Core.Model;
using VirtoCommerce.Xapi.Core.Extensions;
using VirtoCommerce.Xapi.Core.Infrastructure;
using VirtoCommerce.XCart.Core.Validators;

namespace VirtoCommerce.Loyalty.Web;

public class Module : IModule, IHasConfiguration
{
    public ManifestModuleInfo ModuleInfo { get; set; }
    public IConfiguration Configuration { get; set; }

    public void Initialize(IServiceCollection serviceCollection)
    {
        _ = new GraphQLBuilder(serviceCollection, builder =>
        {
            builder.AddSchema(serviceCollection, typeof(XapiAssemblyMarker));
            builder.AddGraphTypeHook<ProductTypeHook>();
            builder.AddGraphTypeHook<LineItemTypeHook>();
            builder.AddGraphTypeHook<ShoppingCartHook>();
        });
        serviceCollection.AddSingleton<ScopedSchemaFactory<XapiAssemblyMarker>>();

        serviceCollection.AddDbContext<LoyaltyDbContext>(options =>
        {
            var databaseProvider = Configuration.GetValue("DatabaseProvider", "SqlServer");
            var connectionString = Configuration.GetConnectionString(ModuleInfo.Id) ?? Configuration.GetConnectionString("VirtoCommerce");

            switch (databaseProvider)
            {
                case "MySql":
                    options.UseMySqlDatabase(connectionString, typeof(MySqlDataAssemblyMarker), Configuration);
                    break;
                case "PostgreSql":
                    options.UsePostgreSqlDatabase(connectionString, typeof(PostgreSqlDataAssemblyMarker), Configuration);
                    break;
                default:
                    options.UseSqlServerDatabase(connectionString, typeof(SqlServerDataAssemblyMarker), Configuration);
                    break;
            }
        });

        // Register services
        serviceCollection.AddTransient<ILoyaltyRepository, LoyaltyRepository>();
        serviceCollection.AddSingleton<Func<ILoyaltyRepository>>(provider => () => provider.CreateScope().ServiceProvider.GetRequiredService<ILoyaltyRepository>());

        serviceCollection.AddTransient<ILoyaltyProgramService, LoyaltyProgramService>();
        serviceCollection.AddTransient<ILoyaltyProgramSearchService, LoyaltyProgramSearchService>();

        serviceCollection.AddTransient<ILoyaltyBalanceOperationLogService, LoyaltyBalanceOperationLogService>();
        serviceCollection.AddTransient<ILoyaltyBalanceOperationLogSearchService, LoyaltyBalanceOperationLogSearchService>();

        serviceCollection.AddTransient<ILoyaltyProgramProductFactorService, LoyaltyProgramProductFactorService>();
        serviceCollection.AddTransient<ILoyaltyProgramProductFactorSearchService, LoyaltyProgramProductFactorSearchService>();
        serviceCollection.AddTransient<ILoyaltyProgramProductFactorListItemSearchService, LoyaltyProgramProductFactorListItemSearchService>();

        serviceCollection.AddTransient<ILoyaltyLogicService, LoyaltyLogicService>();
        serviceCollection.AddTransient<IProductLoyaltyProgramService, LoyaltyLogicService>();

        serviceCollection.AddTransient<ILoyaltyPointsCalculator, LoyaltyPointsCalculator>();

        serviceCollection.AddTransient<ILoyaltyMissionService, LoyaltyMissionService>();
        serviceCollection.AddTransient<ILoyaltyMissionSearchService, LoyaltyMissionSearchService>();
        serviceCollection.AddTransient<ILoyaltyMissionGoalItemService, LoyaltyMissionGoalItemService>();
        serviceCollection.AddTransient<ILoyaltyMissionGoalItemSearchService, LoyaltyMissionGoalItemSearchService>();
        serviceCollection.AddTransient<ILoyaltyMissionGoalItemListItemSearchService, LoyaltyMissionGoalItemListItemSearchService>();
        serviceCollection.AddTransient<ILoyaltyMissionProgressService, LoyaltyMissionProgressService>();
        serviceCollection.AddTransient<ILoyaltyMissionProgressSearchService, LoyaltyMissionProgressSearchService>();
        serviceCollection.AddTransient<ILoyaltyMissionTransactionService, LoyaltyMissionTransactionService>();
        serviceCollection.AddTransient<ILoyaltyMissionTransactionSearchService, LoyaltyMissionTransactionSearchService>();
        serviceCollection.AddTransient<ILoyaltyMissionLogicService, LoyaltyMissionLogicService>();

        serviceCollection.AddTransient<ILoyaltyTierService, LoyaltyTierService>();
        serviceCollection.AddTransient<ILoyaltyTierSearchService, LoyaltyTierSearchService>();
        serviceCollection.AddTransient<ILoyaltyTierAssignmentService, LoyaltyTierAssignmentService>();
        serviceCollection.AddTransient<ILoyaltyTierAssignmentSearchService, LoyaltyTierAssignmentSearchService>();
        serviceCollection.AddTransient<ILoyaltyTierHistoryService, LoyaltyTierHistoryService>();
        serviceCollection.AddTransient<ILoyaltyTierHistorySearchService, LoyaltyTierHistorySearchService>();
        serviceCollection.AddTransient<ILoyaltyTierMetricsService, LoyaltyTierMetricsService>();
        serviceCollection.AddTransient<ILoyaltyTierSavingsService, LoyaltyTierSavingsService>();
        serviceCollection.AddTransient<ILoyaltyTierEvaluationService, LoyaltyTierEvaluationService>();
        serviceCollection.AddTransient<LoyaltyTierHandler>();
        serviceCollection.AddBackgroundJob<ProcessLoyaltyTiersJob, ProcessLoyaltyTiersJobPayload>(triggerable: false);

        // Daily tier review: upgrades, retention at the review date, grace periods and downgrades.
        serviceCollection.AddRecurringJob<EvaluateLoyaltyTiersJob, EvaluateLoyaltyTiersJobPayload>(schedule => schedule
            .WithId("Loyalty.EvaluateTiers")
            .WithCron("0 2 * * *"));

        serviceCollection.AddTransient<LoyaltyProgramHandler>();
        serviceCollection.AddTransient<LoyaltyMissionHandler>();
        serviceCollection.AddBackgroundJob<ProcessLoyaltyOrdersJob, ProcessLoyaltyOrdersJobPayload>(triggerable: false);
        serviceCollection.AddBackgroundJob<ProcessLoyaltyUsersJob, ProcessLoyaltyUsersJobPayload>(triggerable: false);
        serviceCollection.AddBackgroundJob<ProcessLoyaltyMissionsJob, ProcessLoyaltyMissionsJobPayload>(triggerable: false);

        // Schedule expiration of incomplete mission progress for ended missions (same id and daily schedule as before).
        serviceCollection.AddRecurringJob<ExpireLoyaltyMissionsJob, ExpireLoyaltyMissionsJobPayload>(schedule => schedule
            .WithId("Loyalty.ExpireMissions")
            .WithCron("0 0 * * *"));

        serviceCollection.AddTransient<LoyaltyPaymentMethod>();

        serviceCollection.AddSingleton<IAuthorizationHandler, CanAccessLoyaltyAuthorizationHandler>();

        serviceCollection.AddTransient<ILoyaltySettingService, LoyaltySettingService>();

        serviceCollection.AddTransient<ICartValidator<CartValidationContext>, LoyaltyCartValidator>();
        serviceCollection.AddTransient<IValidator<LoyaltyMission>, LoyaltyMissionValidator>();
    }

    public void PostInitialize(IApplicationBuilder appBuilder)
    {
        appBuilder.UseScopedSchema<XapiAssemblyMarker>("loyalty");

        var serviceProvider = appBuilder.ApplicationServices;

        // Register settings
        var settingsRegistrar = serviceProvider.GetRequiredService<ISettingsRegistrar>();
        settingsRegistrar.RegisterSettings(ModuleConstants.Settings.AllSettings, ModuleInfo.Id);

        // Register store settings
        settingsRegistrar.RegisterSettingsForType(ModuleConstants.Settings.StoreSettings, nameof(Store));

        // Register permissions
        var permissionsRegistrar = serviceProvider.GetRequiredService<IPermissionsRegistrar>();
        permissionsRegistrar.RegisterPermissions(ModuleInfo.Id, "Loyalty", ModuleConstants.Security.Permissions.AllPermissions);

        // Apply migrations
        using var serviceScope = serviceProvider.CreateScope();
        using var dbContext = serviceScope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        dbContext.Database.Migrate();

        foreach (var conditionTree in AbstractTypeFactory<LoyaltyProgramConditionAndRewardTreePrototype>.TryCreateInstance().Traverse<IConditionTree>(x => x.AvailableChildren))
        {
            AbstractTypeFactory<IConditionTree>.RegisterType(conditionTree.GetType());
        }

        foreach (var conditionTree in AbstractTypeFactory<LoyaltyProgramProductConditionTreePrototype>.TryCreateInstance().Traverse<IConditionTree>(x => x.AvailableChildren))
        {
            AbstractTypeFactory<IConditionTree>.RegisterType(conditionTree.GetType());
        }

        foreach (var conditionTree in AbstractTypeFactory<LoyaltyMissionConditionAndRewardTreePrototype>.TryCreateInstance().Traverse<IConditionTree>(x => x.AvailableChildren))
        {
            AbstractTypeFactory<IConditionTree>.RegisterType(conditionTree.GetType());
        }

        appBuilder.RegisterEventHandler<OrderChangedEvent, LoyaltyProgramHandler>();
        appBuilder.RegisterEventHandler<UserChangedEvent, LoyaltyProgramHandler>();
        appBuilder.RegisterEventHandler<OrderChangedEvent, LoyaltyMissionHandler>();
        appBuilder.RegisterEventHandler<OrderChangedEvent, LoyaltyTierHandler>();

        // Register payment method
        var paymentMethodsRegistrar = appBuilder.ApplicationServices.GetRequiredService<IPaymentMethodsRegistrar>();
        paymentMethodsRegistrar.RegisterPaymentMethod(() =>
            appBuilder.ApplicationServices.GetService<LoyaltyPaymentMethod>());
    }

    public void Uninstall()
    {
        // Nothing to do here
    }
}
