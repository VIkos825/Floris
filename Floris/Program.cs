using Floris.Data;
using Floris.Services;
using Floris.Services.Payments;
using Floris.Settings;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;

namespace Floris
{
    /// <summary>Точка входа приложения Floris.</summary>
    public class Program
    {
        /// <summary>Настраивает журнал событий (Serilog) и запускает приложение. Необработанные ошибки запуска попадают в журнал.</summary>
        /// <param name="args">Аргументы командной строки.</param>
        public static void Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .WriteTo.File(
                    path: "logs/floris-.log",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 14,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
                .CreateLogger();

            try
            {
                Log.Information("Запуск приложения Floris");
                RunApp(args);
            }
            catch (Exception ex) when (ex is not HostAbortedException && ex.Source != "Microsoft.EntityFrameworkCore.Design")
            {
                Log.Fatal(ex, "Приложение аварийно завершило работу");
                throw;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        /// <summary>Настраивает сервисы, применяет миграции, заполняет БД и запускает веб-сервер.</summary>
        /// <param name="args">Аргументы командной строки.</param>
        private static void RunApp(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Host.UseSerilog();

            builder.Services.AddControllersWithViews();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddDbContext<FlorisDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.Configure<ProjectInfoSettings>(
                builder.Configuration.GetSection(ProjectInfoSettings.SectionName));

            builder.Services
                .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/Account/Login";
                    options.AccessDeniedPath = "/Account/AccessDenied";
                    options.Cookie.Name = "floris_auth";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.ExpireTimeSpan = TimeSpan.FromDays(14);
                    options.SlidingExpiration = true;
                });

            builder.Services.AddSingleton<IPasswordService, PasswordService>();
            builder.Services.AddScoped<IAccountService, AccountService>();
            builder.Services.AddScoped<IStoreService, StoreService>();
            builder.Services.AddScoped<IStoreSelectionService, StoreSelectionService>();
            builder.Services.AddScoped<ICatalogService, CatalogService>();
            builder.Services.AddScoped<ICartStorage, CookieCartStorage>();
            builder.Services.AddScoped<ICartService, CartService>();
            builder.Services.AddScoped<ISlotService, SlotService>();
            builder.Services.AddSingleton<FakeBankClient>();
            builder.Services.AddScoped<IPaymentGateway, FakeBankPaymentAdapter>();
            builder.Services.AddScoped<ICheckoutFacade, CheckoutFacade>();
            builder.Services.AddScoped<IOrderService, OrderService>();
            builder.Services.AddScoped<IAddressService, AddressService>();
            builder.Services.AddScoped<IOrderCancellationService, OrderCancellationService>();
            builder.Services.AddScoped<IStaffOrderService, StaffOrderService>();
            builder.Services.AddScoped<IAdminCatalogService, AdminCatalogService>();
            builder.Services.AddSingleton<IImageStorage, ImageStorage>();

            var app = builder.Build();

            InitializeDatabase(app);

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }
            app.UseStatusCodePagesWithReExecute("/Home/Error", "?code={0}");

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseSerilogRequestLogging();

            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }

        /// <summary>Применяет миграции и заполняет пустую базу начальными данными.</summary>
        /// <param name="app">Собранное приложение.</param>
        private static void InitializeDatabase(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            try
            {
                var db = scope.ServiceProvider.GetRequiredService<FlorisDbContext>();
                var passwords = scope.ServiceProvider.GetRequiredService<IPasswordService>();
                db.Database.Migrate();
                DbSeeder.Seed(db, passwords);
            }
            catch (Exception ex)
            {
                logger.LogCritical(ex, "Не удалось подготовить базу данных. Проверьте строку подключения и миграции.");
                throw;
            }
        }
    }
}
