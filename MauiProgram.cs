
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Components.Authorization;
using StudentGradeManagement.Authentication;
using StudentGradeManagement.Data;
using StudentGradeManagement.Services;
using System.Diagnostics;

namespace StudentGradeManagement
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            // Configure MAUI application
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont(
                        "OpenSans-Regular.ttf",
                        "OpenSansRegular"
                    );
                });

            // Configure SQLite database location
            string databasePath = Path.Combine(
                FileSystem.AppDataDirectory,
                "studentgrades.db"
            );

            // Display database location in Visual Studio Output
            Console.WriteLine("MY DATABASE PATH IS: " + databasePath);
            Debug.WriteLine("MY DATABASE PATH IS: " + databasePath);

            // Register Entity Framework Core with SQLite
            builder.Services.AddDbContext<ApplicationDbContext>(
                options =>
                {
                    options.UseSqlite(
                        $"Data Source={databasePath}"
                    );
                }
            );

            // Register Blazor WebView
            builder.Services.AddMauiBlazorWebView();

            // Register authentication services
            builder.Services.AddAuthorizationCore();

            builder.Services.AddScoped<CustomAuthenticationStateProvider>();

            builder.Services.AddScoped<AuthenticationStateProvider>(
                provider => provider.GetRequiredService<CustomAuthenticationStateProvider>()
            );

            // Register application services
            builder.Services.AddScoped<StudentService>();
            builder.Services.AddScoped<ProgrammeService>();
            builder.Services.AddScoped<AuthenticationService>();
            builder.Services.AddScoped<SubjectService>();
            builder.Services.AddScoped<SemesterService>();
            builder.Services.AddScoped<SubjectOfferingService>();
            builder.Services.AddScoped<AssessmentService>();
            builder.Services.AddScoped<EnrollmentService>();
            builder.Services.AddScoped<MarkService>();
            builder.Services.AddScoped<GradingSchemeService>();
            builder.Services.AddScoped<GradeCalculationService>();
            builder.Services.AddScoped<DashboardService>();
            builder.Services.AddScoped<ReportsService>();


#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
