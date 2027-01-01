using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine.Saving;

/// <summary>
/// Turns everything about living sabpoles but their genomes into files and back. Not what's only for drawing: where their fins are in
/// their beat, and signs of trying to mate.
/// </summary>
internal static class StateFiles
{
    public static StateFile ToFile(Sabpole sabpole)
        => new(
            Files.Format,
            Files.FromVector(sabpole.Position),
            sabpole.Rotation,
            Files.FromVector(sabpole.Velocity),
            sabpole.AngularVelocity,
            sabpole.Age,
            sabpole.Exertion,
            sabpole.Radius,
            sabpole.Energy,
            [
                with(from organ in GetOrgans(sabpole.Body)
                     where organ.Type.State.Count > 0
                     select KeyValuePair.Create<string, OrderedDictionary<string, float?>>(
                         organ.Id.Value,
                         [with(organ.Type.State.Select(state => KeyValuePair.Create(Files.Name(state.Name), state.Get(organ))))]))
            ],
            ToFile(sabpole.Brain, sabpole.ThinkingDue),
            new(
                sabpole.StartingEnergy,
                sabpole.Eaten,
                [with(EnergyUses.All.Select(use => KeyValuePair.Create(Files.Name(use.Name), sabpole.GetSpent(use))))],
                sabpole.Mothered,
                sabpole.Fathered,
                sabpole.EatenAsMeat),
            sabpole.Body.Pregnancy is { } pregnancy ? new(pregnancy.Elapsed, pregnancy.Distance, pregnancy.Grown, GenomeFiles.ToFile(pregnancy.Child)) : null,
            sabpole.LivingDue,
            sabpole.Drift is { } drift ? Files.FromVector(drift) : null,
            sabpole.HealthBesidesAge,
            sabpole.IsAsleep,
            sabpole.Density);

    private static IEnumerable<IOrgan> GetOrgans(SabpoleBody body) => body.GetOrgans<IOrgan>().Prepend(body);

    private static BrainFile ToFile(Brain brain, float thinkingDue)
    {
        var state = brain.GetState();
        return new(
            thinkingDue,
            [with(state.Outputs.Select(output => KeyValuePair.Create(output.Id.Value, output.Output)))],
            [with(state.Connections.Select(connection => KeyValuePair.Create(connection.Id.Value, new ConnectionStateFile(connection.Weight, connection.Nudge, connection.Push))))],
            state.SatisfactionAverage,
            state.Learning is { } learning ? new(learning.Chance, learning.NudgeDue, [.. learning.Trying.Select(nudges => new NudgesFile(nudges.Seed, nudges.Size, nudges.Age, nudges.Left, nudges.Kept))]) : null);
    }

    /// <param name="world">The world it's in.</param>
    /// <param name="id">Its ID.</param>
    /// <param name="phenotype">What it was born as.</param>
    /// <param name="file">The file.</param>
    /// <param name="mutations">Every mutation that a child it's carrying could have, by ID.</param>
    public static Sabpole FromFile(World world, string id, Phenotype phenotype, StateFile file, IReadOnlyDictionary<MutationId, IMutation> mutations)
    {
        Files.CheckFormat(file.Format);

        Sabpole sabpole = new(world, phenotype, file.Radius, file.Energy)
        {
            Id = id,
            Position = Files.ToVector(file.Position),
            Rotation = file.Rotation,
            Velocity = Files.ToVector(file.Velocity),
            AngularVelocity = file.AngularVelocity,
            Mothered = file.History.Mothered,
            Fathered = file.History.Fathered,
        };

        sabpole.Restore(
            file.Health,
            file.Age,
            file.Exertion,
            file.Brain.ThinkingDue,
            file.LivingDue,
            file.History.StartingEnergy,
            file.History.Eaten,
            file.History.EatenAsMeat,
            file.Drift is { } drift ? Files.ToVector(drift) : null,
            file.IsAsleep,
            use => file.History.Spent.GetValueOrDefault(Files.Name(use.Name)),
            file.Density);

        // Anything there's nothing for stays as it was born.
        foreach (var organ in GetOrgans(sabpole.Body))
        {
            if (!file.Organs.TryGetValue(organ.Id.Value, out var values)) continue;

            foreach (var state in organ.Type.State)
            {
                if (values.TryGetValue(Files.Name(state.Name), out var value)) state.Set(organ, value);
            }
        }

        sabpole.Brain.Restore(new(
            [.. file.Brain.Outputs.Select(output => (new OrganId(output.Key), output.Value))],
            [.. file.Brain.Connections.Select(connection => (new OrganId(connection.Key), connection.Value.Weight, connection.Value.Nudge, connection.Value.Push))],
            file.Brain.SatisfactionAverage,
            file.Brain.Learning is { } learning ? new(learning.Chance, learning.NudgeDue, [.. learning.Trying.Select(nudges => new Nudges.State(nudges.Seed, nudges.Size, nudges.Age, nudges.Left, nudges.Kept))]) : null));

        if (file.Pregnancy is { } carried)
        {
            Pregnancy pregnancy = new(world, GenomeFiles.FromFile(carried.Child, world, mutations), carried.Distance);
            pregnancy.Restore(carried.Elapsed, carried.Grown);
            sabpole.Body.Pregnancy = pregnancy;
        }

        return sabpole;
    }
}
