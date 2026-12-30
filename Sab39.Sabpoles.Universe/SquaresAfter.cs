using System.Numerics;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// The squares that come after one of them and might have something within a distance of something in it: see <see cref="WorldGrid.SquaresAfter"/>.
/// </summary>
/// <remarks>
/// For finding every pair of things that are near each other once each: go through every square, and pair up what's in it with whatever else is, and with
/// what's in these. They're the ones to the right of it in the same row, and all those that are near enough in the rows below. Any others are near enough
/// to it that it comes after them.
/// </remarks>
public readonly struct SquaresAfter(WorldGrid grid, GridSquare square, float distance)
{
    private readonly WorldGrid grid = grid;
    private readonly GridSquare square = square;
    private readonly float distance = distance;

    public Enumerator GetEnumerator() => new(this.grid, this.square, this.distance);

    public struct Enumerator
    {
        private readonly WorldGrid grid;
        private readonly GridSquare from;
        private readonly int across;
        private readonly int down;
        private int column;
        private int row;

        internal Enumerator(WorldGrid grid, GridSquare from, float distance)
        {
            this.grid = grid;
            this.from = from;

            // One more if the last squares hang over the world's edges, since there's less of them. Never so many that it would find any both ways round.
            var isUneven = grid.Columns * grid.SquareSize > Torus.Size.X || grid.Rows * grid.SquareSize > Torus.Size.Y;
            var span = (int)float.Ceiling(distance / grid.SquareSize) + (isUneven ? 1 : 0);
            this.across = int.Min(span, (grid.Columns - 1) / 2);
            this.down = int.Min(span, (grid.Rows - 1) / 2);
        }

        /// <summary>
        /// A square, and the way to its top left corner from the first one's.
        /// </summary>
        public (GridSquare Square, Vector2 Offset) Current { get; private set; }

        public bool MoveNext()
        {
            if (this.column < this.across)
            {
                this.column++;
            }
            else
            {
                if (this.row >= this.down) return false;

                this.column = -this.across;
                this.row++;
            }

            var square = this.grid[this.from.Column + this.column, this.from.Row + this.row];
            var offset = square.Corner - this.from.Corner;

            // Over an edge, it's on the other side of the world.
            if (this.column > 0 && offset.X < 0) offset.X += Torus.Size.X;
            if (this.column < 0 && offset.X > 0) offset.X -= Torus.Size.X;
            if (this.row > 0 && offset.Y < 0) offset.Y += Torus.Size.Y;

            Current = (square, offset);
            return true;
        }
    }
}

/// <summary>
/// The squares with any things in them, in the order they're in in the grid: see <see cref="WorldGrid.OccupiedSquares"/>.
/// </summary>
/// <remarks>
/// Always in that order, whenever each came to have something in it, so that a loaded world goes through them just as the original would.
/// </remarks>
public readonly struct OccupiedSquares(WorldGrid grid, ulong[] occupied)
{
    private readonly WorldGrid grid = grid;
    private readonly ulong[] occupied = occupied;

    public Enumerator GetEnumerator() => new(this.grid, this.occupied);

    public struct Enumerator(WorldGrid grid, ulong[] occupied)
    {
        private readonly WorldGrid grid = grid;
        private readonly ulong[] occupied = occupied;
        private int block = -1;
        private ulong left;

        public GridSquare Current { get; private set; } = null!;

        public bool MoveNext()
        {
            while (this.left == 0)
            {
                if (++this.block >= this.occupied.Length) return false;

                this.left = this.occupied[this.block];
            }

            Current = this.grid.Squares[(this.block * 64) + BitOperations.TrailingZeroCount(this.left)];
            this.left &= this.left - 1;

            return true;
        }
    }
}
