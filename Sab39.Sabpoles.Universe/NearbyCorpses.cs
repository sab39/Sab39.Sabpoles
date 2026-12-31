using System.Numerics;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// The corpses in <see cref="NearbySquares"/>, and the way to each of them: see <see cref="WorldGrid.CorpsesNear(Vector2, float)"/>.
/// </summary>
public readonly struct NearbyCorpses(NearbySquares squares)
{
    private readonly NearbySquares squares = squares;

    public Enumerator GetEnumerator() => new(this.squares.GetEnumerator());

    public struct Enumerator
    {
        private NearbySquares.Enumerator squares;
        private List<Corpse>? corpses;
        private Vector2 toCorner;
        private int index;

        internal Enumerator(NearbySquares.Enumerator squares) => this.squares = squares;

        /// <summary>
        /// A corpse, and the way to its middle.
        /// </summary>
        public (Corpse Corpse, Vector2 Offset) Current { get; private set; }

        public bool MoveNext()
        {
            while (this.corpses is null || this.index >= this.corpses.Count)
            {
                if (!this.squares.MoveNext()) return false;

                this.corpses = this.squares.Current.CorpseList;
                this.index = 0;
                if (this.corpses.Count > 0) this.toCorner = this.squares.ToCorner;
            }

            var corpse = this.corpses[this.index++];
            Current = (corpse, this.toCorner + corpse.Position - this.squares.Current.Corner);

            return true;
        }
    }
}