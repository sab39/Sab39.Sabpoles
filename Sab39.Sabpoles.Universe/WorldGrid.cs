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
    /// The fraction of the square its plants and their trunks cover, up to 1, a dying one as much as any other.
    /// </summary>
    /// <remarks>
    /// All of each plant that's in it, though some of that might hang over the edge. Worked out when it's wanted, if any of
    /// them have changed since the last time: see <see cref="ForgetPlantCover"/>.
    /// </remarks>
    public float PlantCover
    {
        get => float.IsNaN(field) ? field = float.Min(1, PlantList.Sum(plant => Circle.Area(plant.Extent)) / this.area) : field;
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

    internal List<Corpse> CorpseList { get; } = [];
    public IReadOnlyList<Corpse> Corpses => CorpseList;

    internal List<IMover> ThingList { get; } = [];

    /// <summary>
    /// The things whose centres were in this square when they were last filed, in the order they came into the world.
    /// </summary>
    public IReadOnlyList<IThing> Things => ThingList;

    /// <summary>
    /// How nourished the ground is here, which is what makes it fertile.
    /// </summary>
    public float Nourishment { get; internal set; }

    /// <summary>
    /// How much of what it's had lately from things living in it still counts towards <see cref="WorldRules.PresenceNourishmentCap"/>.
    /// </summary>
    internal float LatelyFromLiving { get; set; }

    /// <summary>
    /// The same for things dying in it, and <see cref="WorldRules.DeathNourishmentCap"/>.
    /// </summary>
    internal float LatelyFromDying { get; set; }

    /// <summary>
    /// How fertile the ground is here, from 0 to 1: rising quickly with nourishment at first, and
    /// levelling off towards 1.
    /// </summary>
    public float Fertility => 1 - float.Exp(-Nourishment / this.world.Rules.FertileNourishment);

    /// <summary>
    /// Raised at the end of a tick in which any of its plants grew, died a little, came or went, or any of its corpses changed at all, for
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
        this.occupied = new ulong[(this.squares.Length + 63) / 64];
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
    public NearbySquares Near(Vector2 position, float distance) => new(this, position, distance);

    /// <summary>
    /// Every plant in the squares <see cref="Near"/> somewhere, and the way to each from there.
    /// </summary>
    /// <remarks>
    /// No plants can come or go while going through them.
    /// </remarks>
    public NearbyPlants PlantsNear(Vector2 position, float distance) => new(Near(position, distance));

    /// <summary>
    /// The same, but only those in squares that might have some of this in them, centred there. It can't reach any further than <paramref name="distance"/>.
    /// </summary>
    public NearbyPlants PlantsNear(Vector2 position, float distance, Sector within) => new(new(this, position, distance, within));

    /// <summary>
    /// Everything filed in the squares <see cref="Near"/> somewhere.
    /// </summary>
    public NearbyThings ThingsNear(Vector2 position, float distance) => new(Near(position, distance));

    /// <inheritdoc cref="PlantsNear(Vector2, float, Sector)"/>
    public NearbyThings ThingsNear(Vector2 position, float distance, Sector within) => new(new(this, position, distance, within));

    // Plants.

    /// <summary>
    /// How many plants there are, bare trunks included.
    /// </summary>
    public int PlantCount { get; private set; }

    /// <summary>
    /// The radius of the biggest plant or its trunk, or near enough: it only ever errs high, since being eaten
    /// makes plants smaller without it being refreshed until <see cref="UpdateLargestPlantRadius"/>.
    /// </summary>
    public float LargestPlantRadius { get; private set; }

    public void AddPlant(Plant plant)
    {
        var square = At(plant.Position);
        plant.PlaceIn(square);
        square.PlantList.Add(plant);
        PlantCount++;

        NoteChanged(square);
        NotePlantGrowth(plant);
    }

    public void RemovePlant(Plant plant)
    {
        var square = plant.Square;
        if (!square.PlantList.Remove(plant)) return;

        PlantCount--;
        NoteChanged(square);
    }

    /// <summary>
    /// Takes away a plant that <see cref="Plant.IsGone"/>, all but its trunk if it has any.
    /// </summary>
    public void ClearAway(Plant plant)
    {
        if (!plant.HasTrunk)
        {
            RemovePlant(plant);
            return;
        }

        plant.DieBack();
        NoteChanged(plant);
    }

    /// <summary>
    /// Takes note that <paramref name="plant"/> has grown, which might have made it the biggest.
    /// </summary>
    public void NotePlantGrowth(Plant plant) => LargestPlantRadius = float.Max(LargestPlantRadius, plant.Extent);

    public void UpdateLargestPlantRadius()
    {
        LargestPlantRadius = 0;
        foreach (var square in this.squares)
        {
            foreach (var plant in square.PlantList) LargestPlantRadius = float.Max(LargestPlantRadius, plant.Extent);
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

    // Corpses.

    /// <summary>
    /// How many corpses there are.
    /// </summary>
    public int CorpseCount { get; private set; }

    /// <summary>
    /// The radius of the biggest corpse, or more if that's shrunk since they last decayed.
    /// </summary>
    public float LargestCorpseRadius { get; private set; }

    /// <summary>
    /// Every corpse in the squares <see cref="Near"/> somewhere, and the way to each from there.
    /// </summary>
    /// <remarks>
    /// No corpses can come or go while going through them.
    /// </remarks>
    public NearbyCorpses CorpsesNear(Vector2 position, float distance) => new(Near(position, distance));

    /// <inheritdoc cref="PlantsNear(Vector2, float, Sector)"/>
    public NearbyCorpses CorpsesNear(Vector2 position, float distance, Sector within) => new(new(this, position, distance, within));

    public void AddCorpse(Corpse corpse)
    {
        PutIn(At(corpse.Position), corpse);
        CorpseCount++;
        LargestCorpseRadius = float.Max(LargestCorpseRadius, corpse.Radius);
    }

    public void RemoveCorpse(Corpse corpse)
    {
        if (corpse.Square is not { } square) return;

        TakeOut(square, corpse);
        CorpseCount--;
    }

    private void PutIn(GridSquare square, Corpse corpse)
    {
        corpse.Square = square;
        square.CorpseList.Add(corpse);
        NoteCorpsesChanged(square);
    }

    private void TakeOut(GridSquare square, Corpse corpse)
    {
        square.CorpseList.Remove(corpse);
        corpse.Square = null;
        NoteCorpsesChanged(square);
    }

    /// <summary>
    /// Takes note that somebody's eaten some of a corpse, which might be the end of it.
    /// </summary>
    public void NoteEaten(Corpse corpse)
    {
        if (corpse.IsGone) RemoveCorpse(corpse); else if (corpse.Square is { } square) NoteCorpsesChanged(square);
    }

    /// <summary>
    /// Has every corpse drift and decay for <paramref name="seconds"/>, leaving nourishment as it does.
    /// </summary>
    public void StepCorpses(Currents currents, float seconds)
    {
        LargestCorpseRadius = 0;
        if (CorpseCount == 0) return;

        List<Corpse> corpses = [.. this.squares.SelectMany(square => square.CorpseList)];
        foreach (var corpse in corpses)
        {
            corpse.Drift(currents, seconds);
            EnrichByDying(corpse.Position, this.world.Rules.DeathNourishmentPerArea * corpse.Decay(seconds));

            if (corpse.IsGone)
            {
                RemoveCorpse(corpse);
                continue;
            }

            LargestCorpseRadius = float.Max(LargestCorpseRadius, corpse.Radius);

            var (from, to) = (corpse.Square!, At(corpse.Position));
            if (from == to)
            {
                NoteCorpsesChanged(from);
                continue;
            }

            TakeOut(from, corpse);
            PutIn(to, corpse);
        }
    }

    // Things, which move.

    /// <summary>
    /// The biggest radius of any thing, as last worked out by whatever moves them.
    /// </summary>
    public float LargestThingRadius { get; internal set; }

    /// <summary>
    /// Which squares have any things in them, one bit for each.
    /// </summary>
    private readonly ulong[] occupied;

    /// <inheritdoc cref="Universe.OccupiedSquares"/>
    /// <remarks>
    /// Nothing can be filed anywhere else while going through them.
    /// </remarks>
    public OccupiedSquares OccupiedSquares => new(this, this.occupied);

    /// <inheritdoc cref="Universe.SquaresAfter"/>
    public SquaresAfter SquaresAfter(GridSquare square, float distance) => new(this, square, distance);

    /// <summary>
    /// Puts something that's just come into the world in the square it's in.
    /// </summary>
    public void AddThing(IMover thing) => FileIn(At(thing.Position), thing);

    public void RemoveThing(IMover thing)
    {
        if (thing.Square is { } square) TakeOut(square, thing);
        thing.Square = null;
    }

    /// <summary>
    /// Moves something to the square it's in now, if that isn't the one it was in. For whenever it's moved.
    /// </summary>
    public void Refile(IMover thing)
    {
        var position = thing.Position;
        if (thing.Square is { } square)
        {
            if (square.Column == ColumnOf(position.X) && square.Row == RowOf(position.Y)) return;

            TakeOut(square, thing);
        }

        FileIn(At(position), thing);
    }

    private void TakeOut(GridSquare square, IMover thing)
    {
        square.ThingList.Remove(thing);
        if (square.ThingList.Count > 0) return;

        var index = (square.Row * Columns) + square.Column;
        this.occupied[index / 64] &= ~(1UL << (index % 64));
    }

    private void FileIn(GridSquare square, IMover thing)
    {
        // There are only ever a few, and it's usually one of the last.
        var things = square.ThingList;
        var index = things.Count;
        while (index > 0 && things[index - 1].Serial > thing.Serial) index--;

        things.Insert(index, thing);
        thing.Square = square;

        var place = (square.Row * Columns) + square.Column;
        this.occupied[place / 64] |= 1UL << (place % 64);
    }
    // Nourishment.

    /// <summary>
    /// Adds <paramref name="amount"/> of nourishment at <paramref name="position"/>.
    /// </summary>
    public void Enrich(Vector2 position, float amount) => At(position).Nourishment += amount;

    /// <summary>
    /// How long what a square's had from things living in it counts towards the most it can have, in seconds. Only long enough to even it out.
    /// </summary>
    private const float LivingCapTime = 10;

    /// <summary>
    /// Adds what something leaves by living at <paramref name="position"/>, or as much as the square can still have from that.
    /// </summary>
    public void EnrichByLiving(Vector2 position, float amount)
    {
        var square = At(position);
        var added = float.Clamp((this.world.Rules.PresenceNourishmentCap * LivingCapTime) - square.LatelyFromLiving, 0, amount);

        square.LatelyFromLiving += added;
        square.Nourishment += added;
    }

    /// <summary>
    /// The same for what something leaves by dying there.
    /// </summary>
    public void EnrichByDying(Vector2 position, float amount)
    {
        var square = At(position);
        var added = float.Clamp(this.world.Rules.DeathNourishmentCap - square.LatelyFromDying, 0, amount);

        square.LatelyFromDying += added;
        square.Nourishment += added;
    }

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
    /// Fades every square's nourishment by <see cref="WorldRules.NourishmentFadePerSecond"/> and
    /// <see cref="WorldRules.NourishmentLossPerSecond"/>, and blends it towards the average of its four neighbours by
    /// <see cref="WorldRules.NourishmentBlendPerSecond"/>, for <paramref name="seconds"/>. Then
    /// takes stock of how fertile the ground is.
    /// </summary>
    public void StepNourishment(float seconds)
    {
        var keep = float.Pow(1 - this.world.Rules.NourishmentFadePerSecond, seconds);
        var blend = 1 - float.Exp(-this.world.Rules.NourishmentBlendPerSecond * seconds);
        var loss = this.world.Rules.NourishmentLossPerSecond * seconds;
        var stillLiving = float.Exp(-seconds / LivingCapTime);
        var stillDying = float.Exp(-seconds / this.world.Rules.DeathNourishmentCapTime);

        foreach (var square in this.squares)
        {
            var (column, row) = (square.Column, square.Row);
            var neighbours = (this[column - 1, row].Nourishment + this[column + 1, row].Nourishment
                + this[column, row - 1].Nourishment + this[column, row + 1].Nourishment) / 4;

            this.nextNourishment[(row * Columns) + column] = float.Max(0, (keep * (square.Nourishment + (blend * (neighbours - square.Nourishment)))) - loss);
        }

        var total = 0f;
        for (var i = 0; i < this.squares.Length; i++)
        {
            this.squares[i].Nourishment = this.nextNourishment[i];
            this.squares[i].LatelyFromLiving *= stillLiving;
            this.squares[i].LatelyFromDying *= stillDying;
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
        MarkChanged(square);
    }

    private void NoteCorpsesChanged(GridSquare square) => MarkChanged(square);

    private void MarkChanged(GridSquare square)
    {
        if (square.IsDirty) return;

        square.IsDirty = true;
        this.changed.Add(square);
    }

    public void NoteChanged(Plant plant) => NoteChanged(plant.Square);

    /// <summary>
    /// Takes note that a plant has been eaten, to be announced by the plant itself at the end of the
    /// tick.
    /// </summary>
    public void NoteEaten(Plant plant)
    {
        plant.Square.ForgetPlantCover();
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

    internal int ColumnOf(float x) => (int)float.Floor(x / SquareSize);
    internal int RowOf(float y) => (int)float.Floor(y / SquareSize);

    // Dividing is slow, and hardly anything's past an edge.
    internal static int Wrap(int value, int size) => value >= 0 && value < size ? value : ((value % size) + size) % size;
}
