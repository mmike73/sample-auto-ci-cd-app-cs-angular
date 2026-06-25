using System.Collections.Generic;
using System.Linq;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");

// In-memory storage for items
var items = new Dictionary<int, Item>
{
    { 1, new Item { Id = 1, Name = "Item 1", Description = "First item for testing", Status = "Active" } },
    { 2, new Item { Id = 2, Name = "Item 2", Description = "Second item for testing", Status = "Inactive" } },
};
var nextId = 3;

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }))
    .WithName("Health")
    .WithOpenApi();

app.MapGet("/health/live", () => Results.Ok(new { status = "alive" }))
    .WithName("HealthLive")
    .WithOpenApi();

app.MapGet("/health/ready", () => Results.Ok(new { status = "ready" }))
    .WithName("HealthReady")
    .WithOpenApi();

// GET: Retrieve all items
app.MapGet("/api/items", () => Results.Ok(items.Values.ToList()))
    .WithName("GetAllItems")
    .WithOpenApi();

// GET: Retrieve a specific item
app.MapGet("/api/items/{id}", (int id) =>
    items.ContainsKey(id)
        ? Results.Ok(items[id])
        : Results.NotFound(new { message = $"Item with ID {id} not found" }))
    .WithName("GetItemById")
    .WithOpenApi();

// POST: Create a new item
app.MapPost("/api/items", (CreateItemRequest request) =>
    {
        var item = new Item
        {
            Id = nextId++,
            Name = request.Name,
            Description = request.Description ?? string.Empty,
            Status = request.Status ?? "Active"
        };
        items[item.Id] = item;
        return Results.Created($"/api/items/{item.Id}", item);
    })
    .WithName("CreateItem")
    .WithOpenApi();

// PUT: Update an existing item
app.MapPut("/api/items/{id}", (int id, UpdateItemRequest request) =>
    {
        if (!items.ContainsKey(id))
            return Results.NotFound(new { message = $"Item with ID {id} not found" });

        var item = items[id];
        if (!string.IsNullOrEmpty(request.Name))
            item.Name = request.Name;
        if (request.Description != null)
            item.Description = request.Description;
        if (!string.IsNullOrEmpty(request.Status))
            item.Status = request.Status;

        items[id] = item;
        return Results.Ok(item);
    })
    .WithName("UpdateItem")
    .WithOpenApi();

// DELETE: Remove an item
app.MapDelete("/api/items/{id}", (int id) =>
    {
        if (!items.ContainsKey(id))
            return Results.NotFound(new { message = $"Item with ID {id} not found" });

        items.Remove(id);
        return Results.NoContent();
    })
    .WithName("DeleteItem")
    .WithOpenApi();

app.Run();

// Models
record Item
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

record CreateItemRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Status { get; set; }
}

record UpdateItemRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Status { get; set; }
}