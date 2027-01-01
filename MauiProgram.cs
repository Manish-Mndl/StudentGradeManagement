
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudentGradeManagement.Data;
using StudentGradeManagement.Services;

namespace StudentGradeManagement
{
    public static class MauiProgram
    {
        public static MauiApp  CreateMauiApp()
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

            //Register application services
            builder.Services.AddScoped<StudentGradeManagement.Services.StudentService>();

            builder.Services.AddScoped<ProgrammeService>();

            builder.Services.AddScoped<SubjectService>();

            builder.Services.AddScoped<SemesterService>();

            builder.Services.AddScoped<SubjectOfferingService>();

            builder.Services.AddScoped<AssessmentService>();

            builder.Services.AddScoped<EnrollmentService>();

            builder.Services.AddScoped<MarkService>();

            builder.Services.AddScoped<GradingSchemeService>();

            builder.Services.AddScoped<GradeCalculationService>();

            builder.Services.AddScoped<DashboardService>();


#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
