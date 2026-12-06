using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RAQEEB.Common;
using RAQEEB.Common.Audit;
using RAQEEB.Data;
using RAQEEB.DTOs.Common;
using RAQEEB.Entities;
using RAQEEB.Services.Alerts;
using RAQEEB.Services.Audit;
using RAQEEB.Services.Auth;
using RAQEEB.Services.Caregivers;
using RAQEEB.Services.CheckIns;
using RAQEEB.Services.Diagnostics;
using RAQEEB.Services.Patients;
using RAQEEB.Services.Symptoms;
using RAQEEB.Services.Home;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

//builder.Services.AddControllers();
builder.Services.AddControllers(options =>
    {
        // Lists EVERY missing [JsonRequired] field (the .NET message cuts the list short).
        // Added as an instance so its Order (-3000) is used: it must run BEFORE the
        // automatic 400 response of [ApiController] (Order -2000). Add<T>() would run it at 0.
        options.Filters.Add(new JsonRequiredFieldsFilter());

    // Audit log: records every change (and every login attempt) for ALL controllers.
    // Very low order = runs outside the validation filters, so rejected requests are recorded too.
    options.Filters.Add<AuditActionFilter>(AuditActionFilter.FilterOrder);
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = new List<ApiError>();

            foreach (var (key, entry) in context.ModelState)
            {
                foreach (var error in entry.Errors)
                {
                    var message = string.IsNullOrEmpty(error.ErrorMessage)
                        ? error.Exception?.Message ?? string.Empty
                        : error.ErrorMessage;

                    // [JsonRequired] property missing from the body, e.g. PUT /api/Patients/{id}.
                    // The raw .NET message names the C# type, so return one clear error per field.
                    var missing = MissingJsonProperties.Match(message);
                    if (missing.Success)
                    {
                        foreach (System.Text.RegularExpressions.Match name in QuotedName.Matches(missing.Groups[1].Value))
                        {
                            errors.Add(new ApiError
                            {
                                Field = name.Groups[1].Value,
                                Message = "This field is required (send null to clear it)."
                            });
                        }
                        continue;
                    }

                    // Wrong JSON type / format, e.g. "dateOfBirth": "abc" -> key "$.dateOfBirth".
                    if (key.StartsWith("$"))
                    {
                        errors.Add(new ApiError
                        {
                            Field = key.Length > 2 ? key[2..] : string.Empty,
                            Message = key.Length > 2
                                ? "Invalid value or format."
                                : "The request body is not valid JSON."
                        });
                        continue;
                    }

                    errors.Add(new ApiError
                    {
                        Field = key,
                        Message = string.IsNullOrEmpty(message) ? "Invalid value." : message
                    });
                }
            }

            // When the body could not be read, MVC also adds "The dto field is required."
            // for the whole parameter. That extra error only adds noise.
            var bodyErrors = context.ModelState.Keys.Any(k => k.StartsWith("$"));
            if (bodyErrors)
            {
                errors.RemoveAll(e =>
                    !e.Field.Contains('.') &&
                    e.Message == $"The {e.Field} field is required.");
            }

            var response = ApiResponse<object>.FailureResponse(
                "VALIDATION_ERROR",
                "One or more validation errors occurred.",
                errors
            );

            return new BadRequestObjectResult(response);
        };
    });

// Secrets are NOT stored in appsettings.json (it is pushed to GitHub).
// Development: put them in appsettings.Development.json (git-ignored).
// Server:      use environment variables ConnectionStrings__DefaultConnection and Jwt__Key.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection is not set. " +
        "Add it to appsettings.Development.json (git-ignored) or the " +
        "ConnectionStrings__DefaultConnection environment variable.");
}

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is missing or shorter than 32 characters. " +
        "Add a long random key to appsettings.Development.json (git-ignored) " +
        "or the Jwt__Key environment variable.");
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Lock an account for 5 minutes after 5 wrong passwords in a row
        // (stops password-guessing attacks on the login endpoint).
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Any unhandled exception -> ApiResponse JSON (409 for duplicate values, 500 otherwise).
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<IPatientAccessService, PatientAccessService>();

builder.Services.AddScoped<IPatientOverviewService, PatientOverviewService>();

builder.Services.AddScoped<IPatientMedicalHistoryService, PatientMedicalHistoryService>();

builder.Services.AddSingleton<IDiagnosticFileStorage, DiagnosticFileStorage>();

builder.Services.AddScoped<IPatientDiagnosticsService, PatientDiagnosticsService>();

builder.Services.AddScoped<IPatientJournalService, PatientJournalService>();

builder.Services.AddScoped<IPatientAppointmentsService, PatientAppointmentsService>();

builder.Services.AddScoped<IPatientChemotherapyService, PatientChemotherapyService>();

builder.Services.AddScoped<IPatientTreatmentsService, PatientTreatmentsService>();

builder.Services.AddScoped<ITreatmentContextService, TreatmentContextService>();

builder.Services.AddScoped<IHomeService, HomeService>();

builder.Services.Configure<CheckInScheduleOptions>(
    builder.Configuration.GetSection(CheckInScheduleOptions.SectionName));

// Daily check-in symptom library: read once from Data/SymptomLibrary/raqeeb_symptoms.json, kept in memory.
builder.Services.AddSingleton<ISymptomLibrary, SymptomLibrary>();

// Daily check-ins (CTCAE grading) and care-team alerts.
builder.Services.AddScoped<ICheckInService, CheckInService>();

builder.Services.AddScoped<IAlertService, AlertService>();

// Audit log: writer saves entries with its own DbContext; service reads them for the Admin.
builder.Services.AddSingleton<IAuditLogWriter, AuditLogWriter>();

builder.Services.AddScoped<IAuditLogService, AuditLogService>();

// Caregiver ↔ patient links (several patients per caregiver, one primary caregiver per patient).
builder.Services.AddScoped<ICaregiverAssignmentService, CaregiverAssignmentService>();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],

        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey)
        )
    };

    // A token stays valid for 2 hours, so check on EVERY request that the
    // account still exists and is still active. A deactivated user is
    // blocked immediately instead of when their token expires.
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

            var db = context.HttpContext.RequestServices
                .GetRequiredService<ApplicationDbContext>();

            var isActive = userId != null && await db.Users
                .AsNoTracking()
                .AnyAsync(u => u.Id == userId && u.IsActive);

            if (!isActive)
            {
                context.Fail("This account is inactive or no longer exists.");
            }
        }
    };
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
//builder.Services.AddOpenApi();

// Swagger 
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter your JWT token"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// add cors to allow requests from the frontend
// Allowed frontend URLs come from "Cors:AllowedOrigins" in appsettings.json
// (add your deployed frontend URL there when you deploy).
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>();

if (allowedOrigins == null || allowedOrigins.Length == 0)
{
    allowedOrigins = new[] { "http://localhost:5173" };
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .WithExposedHeaders("Content-Disposition");
    });
});


var app = builder.Build();

// Load the symptom library now: a missing or broken file stops startup with a clear list of problems,
// instead of failing later when a patient opens the Symptoms screen.
app.Services.GetRequiredService<ISymptomLibrary>();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var context = services
        .GetRequiredService<ApplicationDbContext>();

    var userManager = services
        .GetRequiredService<UserManager<ApplicationUser>>();

    var roleManager = services
        .GetRequiredService<RoleManager<IdentityRole>>();

    // The first admin's password comes from configuration ("AdminSeed:Password"),
    // never from the source code. Only needed when no admin exists yet.
    await DbSeeder.SeedAsync(
        context,
        userManager,
        roleManager,
        builder.Configuration["AdminSeed:Password"]);

    // Caregiver links created before "primary caregiver" existed get one (no-op when all is fine).
    // Never blocks startup (e.g. if the database migration has not been applied yet).
    try
    {
        await services.GetRequiredService<ICaregiverAssignmentService>().FixMissingPrimariesAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Could not check primary caregivers at startup.");
    }

    // Fake demo users, patients, labs, imaging and PDFs - Development only.
    if (app.Environment.IsDevelopment())
    {
        await DbSeeder.SeedDevelopmentDataAsync(
            context,
            userManager,
            services.GetRequiredService<IDiagnosticFileStorage>(),
            builder.Configuration["DemoSeed:Password"] ?? "Demo@12345");
    }
}

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

// Swagger: always on in Development; on the server only when "Swagger:Enabled" is true
// (set in appsettings.json, can be switched off with the env var Swagger__Enabled=false).
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    // app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Dashboard (React build in wwwroot): "/" serves wwwroot/index.html, and the JS/CSS files are served as static files.
// Only files inside wwwroot are public - appsettings*.json and the app files are not.
app.UseDefaultFiles();
app.UseStaticFiles();

// Use CORS policy
app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();

// Let JSON request bodies be read twice (needed by JsonRequiredFieldsFilter
// to list every missing field). Bodies are small, so the cost is negligible.
app.Use(async (context, next) =>
{
    if (context.Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true)
    {
        context.Request.EnableBuffering();
    }

    await next();
});

app.MapControllers();

// Unknown /api/... address -> JSON 404 (never the dashboard page), so API clients get a clear error.
app.Map("/api/{**rest}", () => Results.NotFound(
    ApiResponse<object>.FailureResponse("NOT_FOUND", "API endpoint not found.")))
    .ExcludeFromDescription(); // not shown in Swagger

// Any other address (e.g. /patients/123) -> the dashboard's index.html, so React Router can show the page
// (also after a browser refresh). If the dashboard is not built into wwwroot, this simply returns 404.
app.MapFallbackToFile("index.html");

app.Run();

// Regexes used by InvalidModelStateResponseFactory above.
public partial class Program
{
    // "...was missing required properties including: 'gender', 'stage'."
    internal static readonly System.Text.RegularExpressions.Regex MissingJsonProperties =
        new(@"missing required properties,? including(?: the following)?: (.+)$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    internal static readonly System.Text.RegularExpressions.Regex QuotedName =
        new(@"'([^']+)'");
}
