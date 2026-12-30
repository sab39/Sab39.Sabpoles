using System.Numerics;

using Sab39.Core.Components;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// One square of the world's grid: the plants growing in it, the things in it this tick, and how
/// nourished its ground is.
/// </summary>
/// <remarks>
/// A plant or anything else belongs to the square its centre is in, whatever it overlaps.
/// </remarks>
public sealed class GridSquare(World world, float size, int column, int row) : IChangeNotifier
{
    private readonly World world = world;

    public int Column { get; } = column;
    public int Row { get; } = row;

    /// <summary>
    /// The square's top left corner, in the world.
    /// </summary>
    public Vector2 Corner { get; } = new Vector2(column, row) * size;

    internal List<Plant> PlantList { get; } = [];
    public IReadOnlyList<Plant> Plants => PlantList;

    private readonly float area = size * size;

    /// <summary>
    /// The fraction of the square its plants cover, up to 1, a dying one as much as any other.
    /// </summary>
    /// <remarks>
    /// All of each plant that's in it, though some of that might hang over the edge. Worked out when it's wanted, if any of
    /// them have changed since the last time: see <see cref="ForgetPlantCover"/>.
    /// </remarks>
    public float PlantCover
    {
        get => float.IsNaN(field) ? field = float.Min(1, PlantList.Sum(plant => plant.Area) / this.area) : field;
        private set;
    } = float.NaN;

    /// <summary>
    /// Has <see cref="PlantCover"/> worked out again, for when any of its plants have changed size, come or gone.
    /// </summary>
    internal void ForgetPlantCover() => PlantCover = float.NaN;

    /// <summary>
    /// How much plants cover the ground here and round about, as of the last <see cref="WorldGrid.WorkOutPlantDensity"/>.
    /// </summary>
    public float PlantDensity { get; internal set; }

    internal List<IThing> ThingList { get; } = [];

    /// <summary>
    /// The things whose centres were in this square when they were last filed, at the start of
    /// this tick's collisions.
    /// </summary>
    public IReadOnlyList<IThing> Things => ThingList;

    /// <summary>
    /// How nourished the ground is here, which is what makes it fertile.
    /// </summary>
    public float Nourishment { get; internal set; }

    /// <summary>
    /// How fertile the ground is here, from 0 to 1: rising quickly with nourishment at first, and
    /// levelling off towards 1.
    /// </summary>
    public float Fertility => 1 - float.Exp(-Nourishment / this.world.Rules.FertileNourishment);

    /// <summary>
    /// Raised at the end of a tick in which any of its plants grew, died a little, came or went, for
    /// redrawing them. Not for a plant being eaten, which the plant announces itself, nor for changes
    /// in nourishment, which change every step everywhere.
    /// </summary>
    public event EventHandler? Changed;

    internal bool IsDirty { get; set; }

    internal void RaiseChanged()
    {
        IsDirty = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>
/// The world as a grid of squares, wrapping round at its edges, so that anything that needs finding
/// by where it is - plants, things that move, nourishment - is found by looking only at the squares round
/// it.
/// </summary>
/// <remarks>
/// Lookups take a distance rather than assuming everything fits in a square's neighbours, so a
/// longer reach or a bigger thing only means looking at more squares.
/// </remarks>
public sealed class WorldGrid
{
    public WorldGrid(World world)
    {
        this.world = world;

        SquareSize = world.Rules.GridSquareSize;
        (Columns, Rows) = SizeWith(SquareSize);

        this.squares = [.. Enumerable.Range(0, Columns * Rows).Select(i => new GridSquare(world, SquareSize, i % Columns, i / Columns))];
        this.nextNourishment = new float[this.squares.Length];
        this.fertilityUpTo = new float[this.squares.Length];
    }

    private readonly World world;

    /// <summary>
    /// How many columns and rows it takes to cover the world with squares this big.
    /// </summary>
    public static (int Columns, int Rows) SizeWith(float squareSize)
        => ((int)float.Ceiling(Torus.Size.X / squareSize), (int)float.Ceiling(Torus.Size.Y / squareSize));

    /// <summary>
    /// How big each square is: <see cref="WorldRules.GridSquareSize"/> as it was when the world was laid out.
    /// </summary>
    public float SquareSize { get; }

    public int Columns { get; }
    public int Rows { get; }

    private readonly GridSquare[] squares;

    public IReadOnlyList<GridSquare> Squares => this.squares;

    /// <summary>
    /// The square at a column and row, wrapping round the world's edges.
    /// </summary>
    public GridSquare this[int column, int row] => this.squares[(Wrap(row, Rows) * Columns) + Wrap(column, Columns)];

    /// <summary>
    /// The square <paramref name="position"/> is in.
    /// </summary>
    public GridSquare At(Vector2 position) => this[ColumnOf(position.X), RowOf(position.Y)];

    /// <summary>
    /// Every square that anything within <paramref name="distance"/> of <paramref name="position"/>
    /// might be in, the short way round the wrapping world, each once.
    /// </summary>
    public IEnumerable<GridSquare> Near(Vector2 position, float distance)
    {
        var span = (int)float.Ceiling(distance / SquareSize);
        var column = ColumnOf(position.X);
        var row = RowOf(position.Y);

        // Never more squares across than the world has, so a long reach doesn't visit any twice.
        var width = int.Min((2 * span) + 1, Columns);
        var height = int.Min((2 * span) + 1, Rows);

        for (var down = 0; down < height; down++)
        {
            for (var across = 0; across < width; across++) yield return this[column - span + across, row - span + down];
        }
    }

    public IEnumerable<Plant> PlantsNear(Vector2 position, float distance)
        => Near(position, distance).SelectMany(square => square.PlantList);

    public IEnumerable<IThing> ThingsNear(Vector2 position, float distance)
        => Near(position, distance).SelectMany(square => square.ThingList);

    // Plants.

    /// <summary>
    /// How many plants there are.
    /// </summary>
    public int PlantCount { get; private set; }

    /// <summary>
    /// The radius of the biggest plant, or near enough: it only ever errs high, since being eaten
    /// makes plants smaller without it being refreshed until <see cref="UpdateLargestPlantRadius"/>.
    /// </summary>
    public float LargestPlantRadius { get; private set; }

    public void AddPlant(Plant plant)
    {
        var square = At(plant.Position);
        square.PlantList.Add(plant);
        PlantCount++;

        NoteChanged(square);
        NotePlantGrowth(plant);
    }

    public void RemovePlant(Plant plant)
    {
        var square = At(plant.Position);
        if (!square.PlantList.Remove(plant)) return;

        PlantCount--;
        NoteChanged(square);
    }

    /// <summary>
    /// Takes note that <paramref name="plant"/> has grown, which might have made it the biggest.
    /// </summary>
    public void NotePlantGrowth(Plant plant) => LargestPlantRadius = float.Max(LargestPlantRadius, plant.Radius);

    public void UpdateLargestPlantRadius()
    {
        LargestPlantRadius = 0;
        foreach (var square in this.squares)
        {
            foreach (var plant in square.PlantList) LargestPlantRadius = float.Max(LargestPlantRadius, plant.Radius);
        }
    }

    /// <summary>
    /// Averages how much plants cover each square with those within <see cref="WorldRules.PlantSmoothing"/>, the nearest counting most, so that a gap
    /// between plants is still among them.
    /// </summary>
    internal void WorkOutPlantDensity()
    {
        var reach = this.world.Rules.PlantSmoothing;
        var span = (int)float.Floor(reach / SquareSize);

        List<(int Across, int Down, float Weight)> near = [];
        for (var down = -span; down <= span; down++)
        {
            for (var across = -span; across <= span; across++)
            {
                var distance = new Vector2(across, down).Length() * SquareSize;
                if (distance <= reach) near.Add((across, down, 1 - (distance / (reach + SquareSize))));
            }
        }

        var total = near.Sum(square => square.Weight);
        foreach (var square in this.squares)
        {
            var cover = 0f;
            foreach (var (across, down, weight) in near) cover += weight * this[square.Column + across, square.Row + down].PlantCover;

            square.PlantDensity = cover / total;
        }
    }

    // Things: refiled every tick, since they move.

    /// <summary>
    /// The biggest radius of any thing as last filed.
    /// </summary>
    public float LargestThingRadius { get; private set; }

    public void FileThings(IEnumerable<IThing> things)
    {
        // Only the squares that had any, rather than every square in the world.
        foreach (var square in this.occupied) square.ThingList.Clear();
        this.occupied.Clear();

        LargestThingRadius = 0;
        foreach (var thing in things)
        {
            var square = At(thing.Position);
            if (square.ThingList.Count == 0) this.occupied.Add(square);

            square.ThingList.Add(thing);
            LargestThingRadius = float.Max(LargestThingRadius, thing.Radius);
        }
    }

    private readonly List<GridSquare> occupied = [];

    // Nourishment.

    /// <summary>
    /// Adds <paramref name="amount"/> of nourishment at <paramref name="position"/>.
    /// </summary>
    public void Enrich(Vector2 position, float amount) => At(position).Nourishment += amount;

    /// <summary>
    /// Takes up to <paramref name="amount"/> of nourishment from the ground at
    /// <paramref name="position"/>: as much as there is, if that's less.
    /// </summary>
    /// <returns>How much it took.</returns>
    public float Deplete(Vector2 position, float amount)
    {
        var square = At(position);
        var taken = float.Min(amount, square.Nourishment);
        square.Nourishment -= taken;

        return taken;
    }

    private readonly float[] nextNourishment;

    /// <summary>
    /// Carries nourishment along with the water for <paramref name="seconds"/>: out of each square
    /// across each edge the water crosses, as much of it as the water that crosses is of the square.
    /// </summary>
    /// <remarks>
    /// None is gained or lost, so it builds up where the water comes together and thins out where it
    /// spreads apart.
    /// </remarks>
    public void CarryNourishment(Currents currents, float seconds)
    {
        if (!currents.IsMoving) return;

        Array.Clear(this.nextNourishment);

        void carry(GridSquare from, GridSquare to, float speed)
        {
            // Backwards across the edge if the water is.
            var (source, target) = speed >= 0 ? (from, to) : (to, from);
            var moved = source.Nourishment * float.Min(0.25f, float.Abs(speed) * seconds / SquareSize);

            this.nextNourishment[(source.Row * Columns) + source.Column] -= moved;
            this.nextNourishment[(target.Row * Columns) + target.Column] += moved;
        }

        foreach (var square in this.squares)
        {
            var (column, row) = (square.Column, square.Row);
            var here = currents[column, row];

            carry(square, this[column + 1, row], (here.X + currents[column + 1, row].X) / 2);
            carry(square, this[column, row + 1], (here.Y + currents[column, row + 1].Y) / 2);
        }

        for (var i = 0; i < this.squares.Length; i++) this.squares[i].Nourishment = float.Max(0, this.squares[i].Nourishment + this.nextNourishment[i]);
    }

    /// <summary>
    /// Each square's fertility added up with every square before it, as of the last
    /// <see cref="StepNourishment"/>: for picking one in proportion to how fertile it is.
    /// </summary>
    private readonly float[] fertilityUpTo;

    /// <summary>
    /// How much fertile ground there is, in world area, as of the last
    /// <see cref="StepNourishment"/>: every square's area times how fertile it is.
    /// </summary>
    public float FertileArea { get; private set; }

    /// <summary>
    /// Fades every square's nourishment by <see cref="WorldRules.NourishmentFadePerSecond"/>, and
    /// blends it towards the average of its four neighbours by
    /// <see cref="WorldRules.NourishmentBlendPerSecond"/>, for <paramref name="seconds"/>. Then
    /// takes stock of how fertile the ground is.
    /// </summary>
    public void StepNourishment(float seconds)
    {
        var keep = float.Pow(1 - this.world.Rules.NourishmentFadePerSecond, seconds);
        var blend = 1 - float.Exp(-this.world.Rules.NourishmentBlendPerSecond * seconds);

        foreach (var square in this.squares)
        {
            var (column, row) = (square.Column, square.Row);
            var neighbours = (this[column - 1, row].Nourishment + this[column + 1, row].Nourishment
                + this[column, row - 1].Nourishment + this[column, row + 1].Nourishment) / 4;

            this.nextNourishment[(row * Columns) + column] = keep * (square.Nourishment + (blend * (neighbours - square.Nourishment)));
        }

        var total = 0f;
        for (var i = 0; i < this.squares.Length; i++)
        {
            this.squares[i].Nourishment = this.nextNourishment[i];
            total += this.squares[i].Fertility;
            this.fertilityUpTo[i] = total;
        }

        FertileArea = total * SquareSize * SquareSize;
    }

    /// <summary>
    /// Somewhere picked in proportion to how fertile the ground is, as of the last
    /// <see cref="StepNourishment"/>: a square picked by its fertility, and anywhere in it. Null if
    /// nowhere is.
    /// </summary>
    public Vector2? RandomFertilePoint()
    {
        var total = this.fertilityUpTo[^1];
        if (total <= 0) return null;

        var index = Array.BinarySearch(this.fertilityUpTo, this.world.Randomness.NextSingle() * total);
        if (index < 0) index = int.Min(~index, this.fertilityUpTo.Length - 1);

        Vector2 within = new(this.world.Randomness.NextSingle(), this.world.Randomness.NextSingle());

        return this.squares[index].Corner + (within * SquareSize);
    }

    /// <summary>
    /// How fertile the ground is at <paramref name="position"/>, from 0 to 1, blended between the
    /// four nearest square centres so there are no steps at square edges.
    /// </summary>
    public float FertilityAt(Vector2 position) => Blended(position, square => square.Fertility);

    /// <summary>
    /// How dense plants are at <paramref name="position"/>, blended the same way: see <see cref="GridSquare.PlantDensity"/>.
    /// </summary>
    public float PlantDensityAt(Vector2 position) => Blended(position, square => square.PlantDensity);

    /// <summary>
    /// Which way the ground round <paramref name="position"/> gets more nourished fastest, and how
    /// fast, per world unit: going by a square's width each way.
    /// </summary>
    public Vector2 NourishmentGradient(Vector2 position)
    {
        var step = SquareSize;
        float at(float x, float y) => Blended(position + new Vector2(x, y), square => square.Nourishment);

        return new Vector2(at(step, 0) - at(-step, 0), at(0, step) - at(0, -step)) / (2 * step);
    }

    /// <summary>
    /// Something about the ground at <paramref name="position"/>, blended between the four nearest
    /// square centres.
    /// </summary>
    private float Blended(Vector2 position, Func<GridSquare, float> valueOf)
    {
        var x = (position.X / SquareSize) - 0.5f;
        var y = (position.Y / SquareSize) - 0.5f;

        var column = (int)float.Floor(x);
        var row = (int)float.Floor(y);
        var across = x - column;
        var down = y - row;

        var top = float.Lerp(valueOf(this[column, row]), valueOf(this[column + 1, row]), across);
        var bottom = float.Lerp(valueOf(this[column, row + 1]), valueOf(this[column + 1, row + 1]), across);

        return float.Lerp(top, bottom, down);
    }

    // Change notification, for drawing.

    private readonly List<GridSquare> changed = [];
    private readonly List<Plant> eaten = [];

    /// <summary>
    /// Takes note that a plant in <paramref name="square"/> has changed other than by being eaten,
    /// to be announced at the end of the tick.
    /// </summary>
    public void NoteChanged(GridSquare square)
    {
        square.ForgetPlantCover();
        if (square.IsDirty) return;

        square.IsDirty = true;
        this.changed.Add(square);
    }

    public void NoteChanged(Plant plant) => NoteChanged(At(plant.Position));

    /// <summary>
    /// Takes note that a plant has been eaten, to be announced by the plant itself at the end of the
    /// tick.
    /// </summary>
    public void NoteEaten(Plant plant)
    {
        At(plant.Position).ForgetPlantCover();
        if (plant.IsDirty) return;

        plant.IsDirty = true;
        this.eaten.Add(plant);
    }

    /// <summary>
    /// Announces every square whose plants changed, and every plant eaten, since the last time.
    /// </summary>
    public void AnnounceChanges()
    {
        foreach (var square in this.changed) square.RaiseChanged();
        this.changed.Clear();

        foreach (var plant in this.eaten) plant.RaiseChanged();
        this.eaten.Clear();
    }

    private int ColumnOf(float x) => (int)float.Floor(x / SquareSize);
    private int RowOf(float y) => (int)float.Floor(y / SquareSize);

    private static int Wrap(int value, int size) => ((value % size) + size) % size;
}
