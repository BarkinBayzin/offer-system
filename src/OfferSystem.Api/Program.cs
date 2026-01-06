using System.Net.Mime;
using System.Text.Json;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using OfferSystem.Api;
using OfferSystem.Api.Approvals;
using OfferSystem.Api.Infrastructure.Messaging;
using OfferSystem.Api.Infrastructure.Messaging.Events;
using OfferSystem.Api.Infrastructure.Outbox;
using OfferSystem.Api.Infrastructure.Swagger;
using OfferSystem.Api.Offers;
using OfferSystem.BuildingBlocks.Messaging;
using OfferSystem.BuildingBlocks.Persistence.Outbox;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
                       ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<MockAuthHeadersOperationFilter>();
});

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

builder.Services.AddCors(options =>
{
    options.AddPolicy("DevCors", policy =>
        policy.WithOrigins("http://localhost:5173")
            .AllowAnyMethod()
            .AllowAnyHeader());
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>(name: "database")
    .AddCheck<RabbitMqHealthCheck>("rabbitmq");

builder.Services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
builder.Services.AddScoped<OutboxDispatcherJob>();
builder.Services.AddHostedService<RabbitMqEventConsumerHostedService>();

#pragma warning disable 618
builder.Services.AddHangfire(config =>
    config.UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UsePostgreSqlStorage(connectionString));
#pragma warning restore 618

builder.Services.AddHangfireServer();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("DevCors");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.MapGet("/", () => "Hello World!");

app.MapHangfireDashboard("/hangfire");

RecurringJob.AddOrUpdate<OutboxDispatcherJob>(
    "outbox-dispatcher",
    job => job.DispatchAsync(),
    "*/10 * * * * *");

app.MapGet("/offers", async (int page, int pageSize, string? status, AppDbContext db) =>
{
    var normalizedPage = page <= 0 ? 1 : page;
    var normalizedPageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);

    var query = db.Offers.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(status))
    {
        query = query.Where(o => o.Status == status);
    }

    var totalCount = await query.CountAsync();

    var items = await query
        .OrderByDescending(o => o.CreatedAtUtc)
        .Skip((normalizedPage - 1) * normalizedPageSize)
        .Take(normalizedPageSize)
        .Select(o => new OfferListItem(
            o.Id,
            o.CompanyId,
            o.CustomerId,
            o.Currency,
            o.Status,
            o.TotalNet,
            o.TotalGross,
            o.TotalDiscount,
            o.CreatedAtUtc,
            o.UpdatedAtUtc))
        .ToListAsync();

    return Results.Ok(new PagedOffersResponse(normalizedPage, normalizedPageSize, totalCount, items));
})
.Produces<PagedOffersResponse>(StatusCodes.Status200OK);

app.MapPost("/offers", async (CreateOfferRequest request, AppDbContext db) =>
{
    var now = DateTime.UtcNow;

    if (string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Trim().Length != 3)
    {
        return Results.BadRequest(new { error = "currency must be a 3-letter code (e.g., EUR)" });
    }

    var currency = request.Currency.Trim().ToUpperInvariant();

    var offer = new Offer
    {
        Id = Guid.NewGuid(),
        CompanyId = request.CompanyId,
        CustomerId = request.CustomerId,
        Currency = currency,
        Status = OfferStatus.Draft,
        TotalNet = 0,
        TotalGross = 0,
        TotalDiscount = 0,
        CreatedAtUtc = now,
        UpdatedAtUtc = now
    };

    db.Offers.Add(offer);
    await db.SaveChangesAsync();

    return Results.Created($"/offers/{offer.Id}", new OfferCreatedResponse(offer.Id, offer.Status));
})
.Produces<OfferCreatedResponse>(StatusCodes.Status201Created)
.Produces(StatusCodes.Status400BadRequest)
.WithOpenApi(op =>
{
    op.Summary = "Create a draft offer";
    op.RequestBody = new OpenApiRequestBody
    {
        Content =
        {
            ["application/json"] = new OpenApiMediaType
            {
                Example = new OpenApiObject
                {
                    ["companyId"] = new OpenApiString(Guid.NewGuid().ToString()),
                    ["customerId"] = new OpenApiString(Guid.NewGuid().ToString()),
                    ["currency"] = new OpenApiString("EUR")
                }
            }
        }
    };
    return op;
});

app.MapGet("/offers/{id:guid}", async (Guid id, AppDbContext db) =>
{
    var offer = await db.Offers.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
    if (offer is null)
    {
        return Results.NotFound();
    }

    var details = MapOfferDetails(offer);
    return Results.Ok(details);
})
.Produces<OfferDetailsResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

app.MapPost("/offers/{id:guid}/items", async (Guid id, AddOfferItemRequest request, AppDbContext db) =>
{
    await using var transaction = await db.Database.BeginTransactionAsync();

    var offerStatus = await db.Offers.AsNoTracking()
        .Where(o => o.Id == id)
        .Select(o => o.Status)
        .FirstOrDefaultAsync();

    if (offerStatus is null)
    {
        return Results.NotFound();
    }

    if (!string.Equals(offerStatus, OfferStatus.Draft, StringComparison.OrdinalIgnoreCase))
    {
        return Results.Json(new { error = "conflict", message = "Offer must be in Draft to add items." }, statusCode: StatusCodes.Status409Conflict);
    }

    var now = DateTime.UtcNow;
    var discount = request.DiscountRate ?? 0m;
    var netUnitPrice = Math.Round(request.ListUnitPrice * (1 - discount), 2);
    var netLineTotal = Math.Round(netUnitPrice * request.Quantity, 2);

    var item = new OfferItem
    {
        Id = Guid.NewGuid(),
        OfferId = id,
        ProductCode = request.ProductCode,
        Quantity = request.Quantity,
        ListUnitPrice = request.ListUnitPrice,
        DiscountRate = discount,
        NetUnitPrice = netUnitPrice,
        NetLineTotal = netLineTotal
    };

    db.OfferItems.Add(item);
    await db.SaveChangesAsync();

    var totalsRow = await db.OfferItems
        .AsNoTracking()
        .Where(oi => oi.OfferId == id)
        .GroupBy(_ => 1)
        .Select(g => new TotalsRow(
            g.Sum(x => x.NetLineTotal),
            g.Sum(x => x.Quantity * x.ListUnitPrice)))
        .FirstOrDefaultAsync() ?? new TotalsRow(0, 0);

    var totalDiscount = totalsRow.TotalGross - totalsRow.TotalNet;

    var affected = await db.Database.ExecuteSqlInterpolatedAsync(
        $"""
        update offers.offers
        set "TotalNet" = {totalsRow.TotalNet},
            "TotalGross" = {totalsRow.TotalGross},
            "TotalDiscount" = {totalDiscount},
            "UpdatedAtUtc" = {now}
        where "Id" = {id}
        """);

    if (affected == 0)
    {
        await transaction.RollbackAsync();
        return Results.NotFound();
    }

    await transaction.CommitAsync();

    var response = new OfferTotalsResponse(id, totalsRow.TotalNet, totalsRow.TotalGross, totalDiscount);

    return Results.Ok(response);
})
.Produces<OfferTotalsResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.Produces(StatusCodes.Status409Conflict);

app.MapPost("/offers/{id:guid}/submit", async (Guid id, AppDbContext db, HttpContext httpContext) =>
{
    var offer = await db.Offers.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
    if (offer is null)
    {
        return Results.NotFound();
    }

    if (offer.Status != OfferStatus.Draft)
    {
        return Results.Json(new { error = "conflict", message = "Offer must be in Draft to submit." }, statusCode: StatusCodes.Status409Conflict);
    }

    if (offer.Items.Count == 0)
    {
        return Results.Json(new { error = "bad_request", message = "Offer must have at least one item to submit." }, statusCode: StatusCodes.Status400BadRequest);
    }

    var now = DateTime.UtcNow;
    var totals = CalculateTotals(offer);

    offer.TotalNet = totals.TotalNet;
    offer.TotalGross = totals.TotalGross;
    offer.TotalDiscount = totals.TotalDiscount;
    offer.Status = OfferStatus.Submitted;
    offer.UpdatedAtUtc = now;
    offer.Version += 1;

    var userContext = GetUserContext(httpContext);

    var evt = new OfferSubmittedIntegrationEvent(offer.Id, offer.TotalNet, userContext.User, now);

    db.OutboxMessages.Add(new OutboxMessage
    {
        Id = Guid.NewGuid(),
        OccurredOnUtc = now,
        Type = nameof(OfferSubmittedIntegrationEvent),
        PayloadJson = JsonSerializer.Serialize(evt),
        ProcessedOnUtc = null,
        Error = null
    });

    await db.SaveChangesAsync();

    return Results.Ok(new OfferStatusResponse(offer.Id, offer.Status));
})
.Produces<OfferStatusResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.Produces(StatusCodes.Status409Conflict);

app.MapGet("/approvals", async (string? state, AppDbContext db) =>
{
    var targetState = state ?? ApprovalState.Pending;
    var approvals = await db.ApprovalRequests
        .AsNoTracking()
        .Where(a => a.State == targetState)
        .ToListAsync();

    var result = approvals.Select(a => new ApprovalListItem(a.Id, a.OfferId, a.State, a.RequiredRole, a.RequestedBy, a.RequestedAtUtc)).ToList();

    return Results.Ok(result);
})
.Produces<List<ApprovalListItem>>(StatusCodes.Status200OK);

app.MapPost("/approvals/{id:guid}/approve", async (Guid id, AppDbContext db, HttpContext httpContext) =>
{
    var approval = await db.ApprovalRequests.FirstOrDefaultAsync(a => a.Id == id);
    if (approval is null)
    {
        return Results.NotFound();
    }

    if (approval.State != ApprovalState.Pending)
    {
        return Results.Conflict(new { message = "Approval is not pending." });
    }

    var userContext = GetUserContext(httpContext);
    if (!HasSufficientRole(approval.RequiredRole, userContext.Role))
    {
        return Results.Json(new { error = "forbidden", message = $"Required role: {approval.RequiredRole}, your role: {userContext.Role}" }, statusCode: StatusCodes.Status403Forbidden);
    }

    var offer = await db.Offers.FirstOrDefaultAsync(o => o.Id == approval.OfferId);
    if (offer is null)
    {
        return Results.NotFound();
    }

    var now = DateTime.UtcNow;

    approval.State = ApprovalState.Approved;
    approval.DecidedAtUtc = now;
    approval.DecidedBy = userContext.User;

    offer.Status = OfferStatus.Approved;
    offer.UpdatedAtUtc = now;
    offer.Version += 1;

    var evt = new OfferApprovedIntegrationEvent(offer.Id, approval.Id, userContext.User, now);

    db.OutboxMessages.Add(new OutboxMessage
    {
        Id = Guid.NewGuid(),
        OccurredOnUtc = now,
        Type = nameof(OfferApprovedIntegrationEvent),
        PayloadJson = JsonSerializer.Serialize(evt),
        ProcessedOnUtc = null,
        Error = null
    });

    await db.SaveChangesAsync();

    return Results.Ok(new { approval.Id, approval.State });
});

app.MapPost("/approvals/{id:guid}/reject", async (Guid id, AppDbContext db, HttpContext httpContext) =>
{
    var approval = await db.ApprovalRequests.FirstOrDefaultAsync(a => a.Id == id);
    if (approval is null)
    {
        return Results.NotFound();
    }

    if (approval.State != ApprovalState.Pending)
    {
        return Results.Conflict(new { message = "Approval is not pending." });
    }

    var userContext = GetUserContext(httpContext);
    if (!HasSufficientRole(approval.RequiredRole, userContext.Role))
    {
        return Results.Json(new { error = "forbidden", message = $"Required role: {approval.RequiredRole}, your role: {userContext.Role}" }, statusCode: StatusCodes.Status403Forbidden);
    }

    var offer = await db.Offers.FirstOrDefaultAsync(o => o.Id == approval.OfferId);
    if (offer is null)
    {
        return Results.NotFound();
    }

    var now = DateTime.UtcNow;

    approval.State = ApprovalState.Rejected;
    approval.DecidedAtUtc = now;
    approval.DecidedBy = userContext.User;

    offer.Status = OfferStatus.Rejected;
    offer.UpdatedAtUtc = now;
    offer.Version += 1;

    var evt = new OfferRejectedIntegrationEvent(offer.Id, approval.Id, userContext.User, now);

    db.OutboxMessages.Add(new OutboxMessage
    {
        Id = Guid.NewGuid(),
        OccurredOnUtc = now,
        Type = nameof(OfferRejectedIntegrationEvent),
        PayloadJson = JsonSerializer.Serialize(evt),
        ProcessedOnUtc = null,
        Error = null
    });

    await db.SaveChangesAsync();

    return Results.Ok(new { approval.Id, approval.State });
});

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = MediaTypeNames.Application.Json;

        var result = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                duration = entry.Value.Duration.TotalMilliseconds,
                error = entry.Value.Exception?.Message
            })
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(result));
    }
});

app.Run();

static (decimal TotalNet, decimal TotalGross, decimal TotalDiscount) CalculateTotals(Offer offer)
{
    var totalList = offer.Items.Sum(i => i.ListUnitPrice * i.Quantity);
    var totalNet = offer.Items.Sum(i => i.NetLineTotal);
    var totalDiscount = totalList - totalNet;

    return (totalNet, totalNet, totalDiscount);
}

static OfferDetailsResponse MapOfferDetails(Offer offer)
{
    var items = offer.Items.Select(MapOfferItem).ToList();
    return new OfferDetailsResponse(
        offer.Id,
        offer.CompanyId,
        offer.CustomerId,
        offer.Currency,
        offer.Status,
        offer.TotalNet,
        offer.TotalGross,
        offer.TotalDiscount,
        offer.CreatedAtUtc,
        offer.UpdatedAtUtc,
        items);
}

static OfferItemDto MapOfferItem(OfferItem item) =>
    new(item.Id, item.ProductCode, item.Quantity, item.ListUnitPrice, item.DiscountRate, item.NetUnitPrice, item.NetLineTotal);

static UserContext GetUserContext(HttpContext context)
{
    var user = context.Request.Headers.TryGetValue("X-User", out var userHeader)
        ? userHeader.ToString()
        : "anonymous";

    var role = context.Request.Headers.TryGetValue("X-Role", out var roleHeader)
        ? roleHeader.ToString()
        : ApprovalRole.Admin;

    return new UserContext(user, role);
}

static bool HasSufficientRole(string requiredRole, string actorRole)
{
    var rank = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        { ApprovalRole.Admin, 1 },
        { ApprovalRole.Manager, 2 },
        { ApprovalRole.Director, 3 }
    };

    var requiredRank = rank.TryGetValue(requiredRole, out var rr) ? rr : 0;
    var actorRank = rank.TryGetValue(actorRole, out var ar) ? ar : 0;

    return actorRank >= requiredRank;
}

record UserContext(string User, string Role);

public record CreateOfferRequest(Guid CompanyId, Guid CustomerId, string Currency);

public record AddOfferItemRequest(string ProductCode, int Quantity, decimal ListUnitPrice, decimal? DiscountRate);

public record OfferCreatedResponse(Guid OfferId, string Status);

public record OfferItemDto(Guid ItemId, string ProductCode, int Quantity, decimal ListUnitPrice, decimal DiscountRate, decimal NetUnitPrice, decimal NetLineTotal);

public record OfferDetailsResponse(Guid OfferId, Guid CompanyId, Guid CustomerId, string Currency, string Status, decimal TotalNet, decimal TotalGross, decimal TotalDiscount, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, List<OfferItemDto> Items);

public record OfferItemsResponse(Guid OfferId, decimal TotalNet, decimal TotalGross, decimal TotalDiscount, List<OfferItemDto> Items);

public record OfferStatusResponse(Guid OfferId, string Status);

public record ApprovalListItem(Guid ApprovalId, Guid OfferId, string State, string RequiredRole, string RequestedBy, DateTime RequestedAtUtc);

public record OfferTotalsResponse(Guid OfferId, decimal TotalNet, decimal TotalGross, decimal TotalDiscount);

public record TotalsRow(decimal TotalNet, decimal TotalGross);

public record OfferListItem(Guid OfferId, Guid CompanyId, Guid CustomerId, string Currency, string Status, decimal TotalNet, decimal TotalGross, decimal TotalDiscount, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);

public record PagedOffersResponse(int Page, int PageSize, int TotalCount, List<OfferListItem> Items);
