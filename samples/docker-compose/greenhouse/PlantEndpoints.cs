namespace Greenhouse;

/// <summary>
/// The routes of the greenhouse. Two of them, and some of their fields, are newer than the reference contract:
/// <c>POST /plants/{id}/waterings</c>, the 404 of an unknown plant, <c>moisture</c> and the <c>flowering</c> status.
/// </summary>
public static class PlantEndpoints
{
    public static void MapPlantEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/plants", (Plants plants) => Results.Ok(plants.All()));

        routes.MapGet("/plants/{id:int}", (int id, Plants plants) =>
            plants.Find(id) is { } plant ? Results.Ok(plant) : UnknownPlant(id));

        routes.MapPost("/plants", (NewPlant request, Plants plants) =>
        {
            var plant = plants.Plant(request.Name, request.Species);
            return Results.Created($"/plants/{plant.Id}", plant);
        });

        routes.MapPost("/plants/{id:int}/waterings", (int id, NewWatering request, Plants plants) =>
            plants.Water(id, request.Liters) is { } watering ? Results.Created($"/plants/{id}", watering) : UnknownPlant(id));
    }

    private static IResult UnknownPlant(int id) => Results.NotFound(new Problem($"No plant {id} in this greenhouse"));
}

public sealed record NewPlant(string Name, string? Species);

public sealed record NewWatering(decimal Liters);

public sealed record Problem(string Error);
