using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Works out how many separate clusters of plants with sabpoles living in them there are, for watching. Nothing in the simulation reads it.
/// </summary>
public static class Clusters
{
    /// <summary>
    /// How wide a gap between plants can be, in world units, for them still to be in the same cluster.
    /// </summary>
    private const float Gap = 30;

    /// <summary>
    /// How many sabpoles there have to be in a cluster for it to count.
    /// </summary>
    private const int LeastSabpoles = 10;

    /// <summary>
    /// How many clusters there are.
    /// </summary>
    /// <remarks>
    /// A cluster is squares where plants cover as much of the ground as it takes to block currents, each near enough to another of them. A sabpole's in one if
    /// it's in one of its squares or right beside one.
    /// </remarks>
    public static int Count(WorldGrid grid, WorldRules rules)
    {
        var span = (int)(Gap / grid.SquareSize);
        Dictionary<GridSquare, int> clusterOf = [];
        List<int> sabpoles = [];

        bool isPlanted(GridSquare square) => square.PlantCover >= rules.BlockingPlantCover;

        foreach (var start in grid.Squares)
        {
            if (!isPlanted(start) || clusterOf.ContainsKey(start)) continue;

            var cluster = sabpoles.Count;
            sabpoles.Add(0);
            clusterOf[start] = cluster;

            Queue<GridSquare> reached = new([start]);
            while (reached.TryDequeue(out var square))
            {
                foreach (var near in Around(grid, square, span))
                {
                    if (isPlanted(near) && clusterOf.TryAdd(near, cluster)) reached.Enqueue(near);
                }
            }
        }

        foreach (var square in grid.Squares)
        {
            if (square.Things.Count == 0) continue;

            foreach (var near in Around(grid, square, 1).Prepend(square))
            {
                if (!clusterOf.TryGetValue(near, out var cluster)) continue;

                sabpoles[cluster] += square.Things.Count;
                break;
            }
        }

        return sabpoles.Count(count => count >= LeastSabpoles);
    }

    private static IEnumerable<GridSquare> Around(WorldGrid grid, GridSquare square, int span)
    {
        for (var down = -span; down <= span; down++)
        {
            for (var across = -span; across <= span; across++) yield return grid[square.Column + across, square.Row + down];
        }
    }
}
