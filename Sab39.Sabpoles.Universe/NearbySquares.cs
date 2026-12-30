using System.Numerics;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// Every square that anything within a distance of somewhere might be in, the short way round the world, each once: see <see cref="WorldGrid.Near"/>.
/// </summary>
/// <remarks>
/// This and the others here are structs with enumerators that are too, rather than <see cref="IEnumerable{T}"/>, because every sabpole goes through
/// several every tick.
/// </remarks>
public readonly struct NearbySquares(WorldGrid grid, Vector2 position, float distance, Sector? within = null)
{
    private readonly WorldGrid grid = grid;
    private readonly Vector2 position = position;
    private readonly float distance = distance;
    private readonly Sector? within = within;

    public Enumerator GetEnumerator() => new(this.grid, this.position, this.distance, this.within);

    public struct Enumerator
    {
        private readonly WorldGrid grid;
        private readonly Vector2 position;
        private readonly Sector? within;

        // How far from its middle anything in a square can be.
        private readonly float squareRadius;

        // These go past the world's edges rather than wrapping.
        private readonly int left;
        private readonly int right;
        private readonly int bottom;
        private int column;
        private int row;

        internal Enumerator(WorldGrid grid, Vector2 position, float distance, Sector? within)
        {
            this.grid = grid;
            this.position = position;
            this.within = within;
            this.squareRadius = grid.SquareSize * float.Sqrt(0.5f);

            (this.left, this.right) = Reached(position.X, distance, Torus.Size.X, grid.SquareSize, grid.Columns);
            (this.row, this.bottom) = Reached(position.Y, distance, Torus.Size.Y, grid.SquareSize, grid.Rows);
            this.column = this.left - 1;

            Current = null!;
        }

        /// <summary>
        /// The first and last columns, or rows, that anything this far away might be in. Never more of them than the world has, with as many each way, so that
        /// none comes up twice. Further than halfway round the world, what's right on the other side can come up as slightly the longer way round.
        /// </summary>
        private static (int First, int Last) Reached(float from, float distance, float worldSize, float squareSize, int count)
        {
            var (low, high) = (from - distance, from + distance);

            // Past an edge, counted from the other one, since the last square can hang over it.
            var first = low < 0 ? (int)float.Floor((low + worldSize) / squareSize) - count : (int)float.Floor(low / squareSize);
            var last = high >= worldSize ? (int)float.Floor((high - worldSize) / squareSize) + count : (int)float.Floor(high / squareSize);
            if (distance * 2 < worldSize && last - first < count) return (first, last);

            var middle = (int)float.Floor(from / squareSize);
            return (middle - (count / 2), middle - (count / 2) + count - 1);
        }

        public GridSquare Current { get; private set; }

        /// <summary>
        /// The way to the top left corner of <see cref="Current"/>, which can be over one of the world's edges.
        /// </summary>
        internal readonly Vector2 ToCorner
        {
            get
            {
                var toCorner = Current.Corner - this.position;
                if (this.column == Current.Column && this.row == Current.Row) return toCorner;

                Vector2 timesRound = new((this.column - Current.Column) / this.grid.Columns, (this.row - Current.Row) / this.grid.Rows);
                return toCorner + (timesRound * Torus.Size);
            }
        }

        public bool MoveNext()
        {
            while (MoveToNext())
            {
                if (this.within is not { } sector || sector.MightTouch(ToCorner + new Vector2(this.grid.SquareSize / 2), this.squareRadius)) return true;
            }

            return false;
        }

        private bool MoveToNext()
        {
            if (this.column < this.right)
            {
                this.column++;
            }
            else
            {
                if (this.row >= this.bottom) return false;

                this.column = this.left;
                this.row++;
            }

            Current = this.grid[this.column, this.row];
            return true;
        }
    }
}

/// <summary>
/// The plants in <see cref="NearbySquares"/>, and the way to each of them: see <see cref="WorldGrid.PlantsNear"/>.
/// </summary>
/// <remarks>
/// The way to each square is worked out once, and each plant knows where it is in its square. So getting the way to a plant takes nothing but adding
/// those up, without going the short way round the world for each.
/// </remarks>
public readonly struct NearbyPlants(NearbySquares squares)
{
    private readonly NearbySquares squares = squares;

    public Enumerator GetEnumerator() => new(this.squares.GetEnumerator());

    public struct Enumerator
    {
        private NearbySquares.Enumerator squares;
        private List<Plant>? plants;
        private Vector2 toCorner;
        private int index;

        internal Enumerator(NearbySquares.Enumerator squares) => this.squares = squares;

        /// <summary>
        /// A plant, and the way to its middle.
        /// </summary>
        public (Plant Plant, Vector2 Offset) Current { get; private set; }

        public bool MoveNext()
        {
            while (this.plants is null || this.index >= this.plants.Count)
            {
                if (!this.squares.MoveNext()) return false;

                this.plants = this.squares.Current.PlantList;
                this.index = 0;
                if (this.plants.Count > 0) this.toCorner = this.squares.ToCorner;
            }

            var plant = this.plants[this.index++];
            Current = (plant, this.toCorner + plant.PositionInSquare);

            return true;
        }
    }
}

/// <summary>
/// The things in <see cref="NearbySquares"/>: see <see cref="WorldGrid.ThingsNear"/>.
/// </summary>
/// <remarks>
/// Without the way to each, unlike <see cref="NearbyPlants"/>, since they move about in their squares.
/// </remarks>
public readonly struct NearbyThings(NearbySquares squares)
{
    private readonly NearbySquares squares = squares;

    public Enumerator GetEnumerator() => new(this.squares.GetEnumerator());

    public struct Enumerator
    {
        private NearbySquares.Enumerator squares;
        private List<IMover>? things;
        private int index;

        internal Enumerator(NearbySquares.Enumerator squares) => this.squares = squares;

        public IThing Current { get; private set; } = null!;

        public bool MoveNext()
        {
            while (this.things is null || this.index >= this.things.Count)
            {
                if (!this.squares.MoveNext()) return false;

                this.things = this.squares.Current.ThingList;
                this.index = 0;
            }

            Current = this.things[this.index++];
            return true;
        }
    }
}
