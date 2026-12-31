using System.Collections.Immutable;
using System.Numerics;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// How the water is moving: a steady flow over the whole world, a pattern on top that varies from place to place and over time, and
/// <see cref="Eddies"/> among the plants.
/// </summary>
/// <remarks>
/// The pattern is a few waves added together, each pushing the water back and forth along a line of
/// its own, with whole numbers of wavelengths across the world so that it wraps. It isn't only
/// swirls: there are places where the water comes together and places where it spreads apart, so
/// what drifts in it gathers. It depends only on the seed and the time.
///
/// Plants block both, where they are and for some way downstream, whichever way each is flowing there.
///
/// All but the eddies are worked out for the middle of each square of the grid, once a second, and blended between them,
/// since they change slowly over both space and time.
/// </remarks>
public sealed class Currents
{
    private const int WaveCount = 6;

    /// <summary>
    /// The most wavelengths any wave has across the world either way.
    /// </summary>
    private const int MostWavelengths = 3;

    /// <summary>
    /// Mixed into the seed, so that the pattern has nothing to do with the simulation's own random
    /// numbers.
    /// </summary>
    private const int SeedMixer = 0x43757272;

    /// <param name="Across">How the phase changes across the world, in radians per world unit.</param>
    /// <param name="Push">Which way it pushes the water, as a unit vector.</param>
    /// <param name="Phase">Where in the wave it starts, in radians.</param>
    /// <param name="Turns">How many times it goes round per <see cref="WorldRules.CurrentPeriod"/>.</param>
    private readonly record struct Wave(Vector2 Across, Vector2 Push, float Phase, float Turns);

    private readonly ImmutableArray<Wave> waves;
    private readonly World world;
    private readonly WorldGrid grid;

    /// <summary>
    /// The varying part in each square, before plants block it.
    /// </summary>
    private readonly Vector2[] varying;

    /// <summary>
    /// The steady part, before plants block it.
    /// </summary>
    private Vector2 steady;

    /// <summary>
    /// How much of the ground upstream of each square is thicket, the way the steady part flows, from 0 to 1 and counting the nearest most.
    /// </summary>
    private readonly float[] steadyCover;

    /// <summary>
    /// The same, the way the varying part flows in that square.
    /// </summary>
    private readonly float[] varyingCover;

    private long millis;
    private long second = -1;

    /// <summary>
    /// The rules it was last worked out by, so that changing any of them shows straight away.
    /// </summary>
    private (float Speed, float Direction, float Variation, float Period, float Reach, float Spread, float Smoothing, float Cover, float SteadyBlocking, float VariationBlocking) workedOutBy;

    public Currents(World world, WorldGrid grid, int seed)
    {
        this.world = world;
        this.grid = grid;
        this.varying = new Vector2[grid.Squares.Count];
        this.steadyCover = new float[grid.Squares.Count];
        this.varyingCover = new float[grid.Squares.Count];
        this.apartFromEddies = new Vector2[grid.Squares.Count];
        this.eddyFlows = new Vector2[grid.Squares.Count];
        Eddies = new(world, grid);

        SeededRandom random = new(seed ^ SeedMixer);
        this.waves = [.. Enumerable.Range(0, WaveCount).Select(_ => NewWave(random))];
    }

    private static Wave NewWave(SeededRandom random)
    {
        int across, down;
        do
        {
            across = random.Next((2 * MostWavelengths) + 1) - MostWavelengths;
            down = random.Next((2 * MostWavelengths) + 1) - MostWavelengths;
        }
        while (across == 0 && down == 0);

        var (sin, cos) = float.SinCos(random.NextSingle() * float.Tau);

        return new(
            new Vector2(across, down) * float.Tau / Torus.Size,
            new(cos, sin),
            random.NextSingle() * float.Tau,
            0.5f + random.NextSingle());
    }

    public Eddies Eddies { get; }

    /// <summary>
    /// Whether the water moves at all in this world.
    /// </summary>
    public bool IsMoving => this.world.Rules.CurrentSpeed != 0 || this.world.Rules.CurrentVariation != 0 || this.world.Rules.EddySpeed != 0;

    // Keeping up to date.

    /// <summary>
    /// Brings it up to date with how long the world has been running, if it's been a second
    /// since the last time or its rules have changed. Eddies fade in and out all the time.
    /// </summary>
    public void Update(long millis)
    {
        this.millis = millis;
        Eddies.Update(millis);

        var isNewSecond = millis / 1000 != this.second;
        if (!isNewSecond && rulesNow == this.workedOutBy) return;

        this.grid.WorkOutPlantDensity();
        if (isNewSecond)
        {
            this.second = millis / 1000;
            Eddies.Step();
        }

        WorkOutFlows();
        WorkOutCoverUpstream();
        WorkOutApartFromEddies();
    }

    private (float, float, float, float, float, float, float, float, float, float) rulesNow
    {
        get
        {
            var rules = this.world.Rules;
            return (rules.CurrentSpeed, rules.CurrentDirection, rules.CurrentVariation, rules.CurrentPeriod, rules.ShelterReach, rules.ShelterSpread, rules.PlantSmoothing, rules.BlockingPlantCover, rules.SteadyBlocking,
                rules.VariationBlocking);
        }
    }

    /// <summary>
    /// What there is to save, since it depends on where plants were: when it was last worked out, in whole seconds, and how much
    /// of the ground upstream of each square was thicket then, for each part. There are the <see cref="Eddies"/> too.
    /// </summary>
    internal (long Second, IReadOnlyList<float> SteadyCover, IReadOnlyList<float> VaryingCover) State => (this.second, this.steadyCover, this.varyingCover);

    /// <summary>
    /// Carries on from a <see cref="State"/> and the eddies there were.
    /// </summary>
    internal void Restore((long Second, IReadOnlyList<float> SteadyCover, IReadOnlyList<float> VaryingCover) state, IEnumerable<Eddy> eddies, long millis)
    {
        (this.second, this.millis) = (state.Second, millis);
        for (var i = 0; i < this.steadyCover.Length; i++) (this.steadyCover[i], this.varyingCover[i]) = (state.SteadyCover[i], state.VaryingCover[i]);

        WorkOutFlows();
        WorkOutApartFromEddies();
        Eddies.Restore(eddies, millis);
    }

    private void WorkOutFlows()
    {
        this.workedOutBy = rulesNow;

        this.steady = steadyDirection * this.world.Rules.CurrentSpeed;

        // So that the variation's average size, as a root mean square, is what the rule says.
        var size = this.world.Rules.CurrentVariation * float.Sqrt(2f / WaveCount);

        for (var i = 0; i < this.varying.Length; i++)
        {
            var middle = MiddleOf(this.grid.Squares[i]);
            var flow = Vector2.Zero;

            foreach (var wave in this.waves)
            {
                var phase = wave.Phase + Vector2.Dot(wave.Across, middle) + (float.Tau * wave.Turns * this.second / this.world.Rules.CurrentPeriod);
                flow += wave.Push * (size * float.Sin(phase));
            }

            this.varying[i] = flow;
        }
    }

    /// <summary>
    /// Which way the steady part flows, as a unit vector.
    /// </summary>
    private Vector2 steadyDirection
    {
        get
        {
            var (sin, cos) = float.SinCos(float.DegreesToRadians(this.world.Rules.CurrentDirection));
            return new(cos, sin);
        }
    }

    private Vector2 MiddleOf(GridSquare square) => square.Corner + new Vector2(this.grid.SquareSize / 2);

    // Shelter.

    private void WorkOutCoverUpstream()
    {
        var steadyCone = ConeUpstream(steadyDirection);

        // The varying part goes a different way in every square, so its cones are for the nearest of so many directions.
        var varyingCones = new List<(int Across, int Down, float Weight)>?[ConeDirections];

        foreach (var (i, square) in this.grid.Squares.Index())
        {
            this.steadyCover[i] = CoverIn(steadyCone, square);

            var turns = float.Atan2(this.varying[i].Y, this.varying[i].X) / float.Tau;
            var nearest = WorldGrid.Wrap((int)float.Round(turns * ConeDirections), ConeDirections);
            var (sin, cos) = float.SinCos(nearest * float.Tau / ConeDirections);
            this.varyingCover[i] = CoverIn(varyingCones[nearest] ??= ConeUpstream(new(cos, sin)), square);
        }
    }

    private const int ConeDirections = 64;

    /// <summary>
    /// How much of a cone is thicket. Plants that aren't dense enough to be one count for as far as they get towards it.
    /// </summary>
    private float CoverIn(List<(int Across, int Down, float Weight)> cone, GridSquare square)
    {
        var cover = 0f;
        foreach (var (across, down, weight) in cone)
        {
            cover += weight * float.Min(1, this.grid[square.Column + across, square.Row + down].PlantDensity / this.world.Rules.BlockingPlantCover);
        }

        return cover;
    }

    /// <summary>
    /// The squares in a rough cone upstream of any square where the water flows in <paramref name="direction"/>, itself included, as how far
    /// away they are, and how much each counts for, which comes to 1.
    /// </summary>
    /// <remarks>
    /// Each distance counts for less the further it is, and is shared between however many squares wide the cone is there.
    /// </remarks>
    private List<(int Across, int Down, float Weight)> ConeUpstream(Vector2 direction)
    {
        var size = this.grid.SquareSize;
        var reach = this.world.Rules.ShelterReach;
        var widening = float.Tan(float.DegreesToRadians(this.world.Rules.ShelterSpread));

        var upstream = -direction;
        Vector2 sideways = new(-upstream.Y, upstream.X);

        List<(int Across, int Down, float Weight)> cone = [(0, 0, 1)];
        var span = (int)float.Ceiling(reach / size);

        for (var down = -span; down <= span; down++)
        {
            for (var across = -span; across <= span; across++)
            {
                var offset = new Vector2(across, down) * size;
                var ahead = Vector2.Dot(offset, upstream);
                var aside = float.Abs(Vector2.Dot(offset, sideways));
                if (ahead <= 0 || offset.Length() > reach || aside > (size / 2) + (ahead * widening)) continue;

                cone.Add((across, down, (1 - (ahead / (reach + size))) / (1 + (2 * ahead * widening / size))));
            }
        }

        var total = cone.Sum(square => square.Weight);
        return [.. cone.Select(square => square with { Weight = square.Weight / total })];
    }

    // How it's moving.

    /// <summary>
    /// How fast the water is moving in the middle of a square, wrapping round the world's edges, in
    /// world units per second.
    /// </summary>
    public Vector2 this[int column, int row]
    {
        get
        {
            if (this.eddyFlowsAt != this.millis) WorkOutEddyFlows();

            var index = IndexOf(column, row);
            return this.apartFromEddies[index] + this.eddyFlows[index];
        }
    }

    /// <summary>
    /// How fast eddies move the water in the middle of each square, as of <see cref="eddyFlowsAt"/>: only worked out when it's wanted, which
    /// isn't every tick.
    /// </summary>
    private readonly Vector2[] eddyFlows;
    private long eddyFlowsAt = -1;

    private void WorkOutEddyFlows()
    {
        this.eddyFlowsAt = this.millis;
        for (var i = 0; i < this.eddyFlows.Length; i++) this.eddyFlows[i] = Eddies.FlowAt(MiddleOf(this.grid.Squares[i]));
    }

    /// <summary>
    /// How fast the steady and varying parts are between them in the middle of a square: slower the more plants block them, as
    /// <see cref="WorldRules.SteadyBlocking"/> and <see cref="WorldRules.VariationBlocking"/> say.
    /// </summary>
    private readonly Vector2[] apartFromEddies;

    private void WorkOutApartFromEddies()
    {
        var rules = this.world.Rules;
        for (var i = 0; i < this.apartFromEddies.Length; i++)
        {
            this.apartFromEddies[i] = (this.steady * float.Max(0, 1 - (rules.SteadyBlocking * this.steadyCover[i])))
                + (this.varying[i] * float.Max(0, 1 - (rules.VariationBlocking * this.varyingCover[i])));
        }
    }

    private int IndexOf(int column, int row) => (WorldGrid.Wrap(row, this.grid.Rows) * this.grid.Columns) + WorldGrid.Wrap(column, this.grid.Columns);

    /// <summary>
    /// How fast the water is moving at <paramref name="position"/>, in world units per second.
    /// </summary>
    /// <remarks>
    /// Eddies can be small, so they're not blended between squares like the rest.
    /// </remarks>
    public Vector2 At(Vector2 position)
    {
        if (!IsMoving) return Vector2.Zero;

        var x = (position.X / this.grid.SquareSize) - 0.5f;
        var y = (position.Y / this.grid.SquareSize) - 0.5f;

        var column = (int)float.Floor(x);
        var row = (int)float.Floor(y);

        var (columns, rows) = (this.grid.Columns, this.grid.Rows);
        var (left, above) = (WorldGrid.Wrap(column, columns), WorldGrid.Wrap(row, rows) * columns);
        var right = left + 1 == columns ? 0 : left + 1;
        var below = above + columns == rows * columns ? 0 : above + columns;

        var top = Vector2.Lerp(this.apartFromEddies[above + left], this.apartFromEddies[above + right], x - column);
        var bottom = Vector2.Lerp(this.apartFromEddies[below + left], this.apartFromEddies[below + right], x - column);

        return Vector2.Lerp(top, bottom, y - row) + Eddies.FlowAt(position);
    }

    /// <summary>
    /// How fast the water at <paramref name="position"/> carries something of this mass along: as
    /// fast as it's moving up to <see cref="WorldRules.CurrentMass"/>, and past that in inverse
    /// proportion to its mass.
    /// </summary>
    public Vector2 Drift(Vector2 position, float mass) => At(position) * float.Min(1, this.world.Rules.CurrentMass / mass);
}
