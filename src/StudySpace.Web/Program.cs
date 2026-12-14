using System.Text.Json.Serialization;
using StudySpace.Core.Exceptions;
using StudySpace.Core.Infrastructure;
using StudySpace.Core.Interfaces;
using StudySpace.Core.Models;
using StudySpace.Core.Services;

var app = StudySpaceAppHost.BuildApp(args);
app.Run();

// helper used both at runtime and inside Playwright E2E tests to host the app in-process
public static class StudySpaceAppHost
{
    public static WebApplication BuildApp(string[] args, string? webRootPath = null)
    {
        var builder = webRootPath is null
            ? WebApplication.CreateBuilder(args)
            : WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = args,
                WebRootPath = webRootPath
            });

        // return enums as strings ("Active", "QuietPod") in JSON responses
        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

        builder.Services.AddSingleton<IStudyRoomRepository, InMemoryStudyRoomRepository>();
        builder.Services.AddSingleton<IReservationRepository, InMemoryReservationRepository>();
        builder.Services.AddSingleton<IBillingGateway, DemoBillingGateway>();
        builder.Services.AddSingleton<IEmailDispatcher, DemoEmailDispatcher>();
        builder.Services.AddSingleton<ITimeProvider, SystemTimeProvider>();
        builder.Services.AddSingleton<FeeEstimator>();
        builder.Services.AddSingleton<ReservationCancellationPolicy>();
        builder.Services.AddSingleton<ReservationManager>();

        var app = builder.Build();

        // serve static files from wwwroot
        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapGet("/api/spaces", (ReservationManager manager) => Results.Ok(manager.GetRooms()));

        app.MapGet("/api/spaces/availability", (DateOnly date, int startHour, int endHour, ReservationManager manager) =>
        {
            try
            {
                return Results.Ok(manager.GetSlotAvailability(date, startHour, endHour));
            }
            catch (ReservationValidationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        app.MapGet("/api/overview", (ReservationManager manager) => Results.Ok(manager.GetOverview()));

        app.MapGet("/api/estimate", (
            int roomId,
            DateOnly date,
            int startHour,
            int endHour,
            int attendees,
            bool includeEquipmentKit,
            bool isStudent,
            string? voucherCode,
            ReservationManager manager) =>
        {
            try
            {
                var estimate = manager.EstimateFee(roomId, date, startHour, endHour, attendees, includeEquipmentKit, isStudent, voucherCode);
                return Results.Ok(estimate);
            }
            catch (StudyRoomNotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
            catch (ReservationValidationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        app.MapGet("/api/reservations", (int? roomId, ReservationStatus? status, ReservationManager manager) =>
            Results.Ok(manager.GetReservations(roomId, status)));

        app.MapPost("/api/reservations", (CreateReservationRequest request, ReservationManager manager) =>
        {
            try
            {
                var created = manager.CreateReservation(request);
                return Results.Created($"/api/reservations/{created.Id}", created);
            }
            catch (StudyRoomNotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
            catch (ReservationValidationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
            catch (SlotUnavailableException ex)
            {
                return Results.Conflict(new { error = ex.Message });
            }
            catch (BillingFailedException ex)
            {
                return Results.Json(new { error = ex.Message }, statusCode: StatusCodes.Status502BadGateway);
            }
        });

        app.MapPost("/api/reservations/{id:int}/cancel", (int id, ReservationManager manager) =>
        {
            try
            {
                var outcome = manager.CancelReservation(id);
                return Results.Ok(outcome);
            }
            catch (ReservationNotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
            catch (CancellationNotAllowedException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
            catch (BillingFailedException ex)
            {
                return Results.Json(new { error = ex.Message }, statusCode: StatusCodes.Status502BadGateway);
            }
        });

        // test-only reset route enabled in Development and Testing environments
        if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
        {
            app.MapPost("/api/test/clear", (IReservationRepository repo) =>
            {
                repo.Clear();
                return Results.NoContent();
            });
        }

        return app;
    }
}

// required by WebApplicationFactory<Program> in integration tests
public partial class Program { }
