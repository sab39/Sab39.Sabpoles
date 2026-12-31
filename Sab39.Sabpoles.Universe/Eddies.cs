using System.Numerics;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// Every <see cref="Eddy"/> there is just now. They come and go wherever plants are dense.
/// </summary>
/// <remarks>
/// They never push anything out into open water: wherever one moves the water, there are dense plants there and for some way all round. One that stops being so, because the plants have gone, fades out.
/// </remarks>
public sealed class Eddies(World world, WorldGrid grid)
{
    private readonly World world = world;
    private readonly WorldGrid grid = grid;

    private List<Eddy> all = [];

    public IReadOnlyList<Eddy> All => this.all;

    /// <summary>
    /// The eddies that could move the water somewhere in each square, for finding those that do without going through them all.
    /// </summary>
    private readonly List<FiledEddy>[] bySquare = [.. grid.Squares.Select(_ => new List<FiledEddy>())];

    /// <summary>
    /// An eddy, with how strong it is kept for as long as that's the same, since many places in it are asked about each tick.
    /// </summary>
    private sealed class FiledEddy(Eddy eddy, WorldRules rules)
    {
        private readonly Eddy eddy = eddy;
        private readonly Vector2 centre = eddy.Centre;

        // How far from the centre it moves the water, squared, with a little over for rounding. Many of the places asked about are in a square it reaches but not in it.
        private readonly float furthestSquared = Square(eddy.Radius * Eddy.OuterEdge(rules) * 1.001f);
        private readonly float nearestSquared = Square(eddy.Radius * eddy.InnerEdge(rules) * 0.999f);

        private static float Square(float distance) => distance * distance;

        private float strength;
        private long strengthAt = -1;

        public Vector2 FlowAt(Vector2 position, long millis, WorldRules rules)
        {
            var offset = Torus.Offset(this.centre, position);
            var distanceSquared = offset.LengthSquared();
            if (distanceSquared > this.furthestSquared || distanceSquared < this.nearestSquared) return Vector2.Zero;

            var flow = this.eddy.FullFlow(offset, rules);
            if (flow == Vector2.Zero) return flow;

            if (this.strengthAt != millis) (this.strength, this.strengthAt) = (this.eddy.StrengthAt(millis), millis);

            return flow * this.strength;
        }
    }

    private long millis;

    /// <summary>
    /// Puts back the eddies there were when the world was saved.
    /// </summary>
    internal void Restore(IEnumerable<Eddy> eddies, long millis)
    {
        this.millis = millis;
        this.all = [.. eddies];
        File();
    }

    /// <summary>
    /// Brings how far they've faded in or out up to date.
    /// </summary>
    internal void Update(long millis) => this.millis = millis;

    /// <summary>
    /// Has some end and others begin. For once a second.
    /// </summary>
    internal void Step()
    {
        WorkOutRoom();

        this.all = [.. this.all.Where(eddy => !eddy.IsOverAt(this.millis)).Select(eddy => CanStay(eddy) ? eddy : eddy.FadingFrom(this.millis))];
        if (this.world.Rules.EddySpeed > 0) Begin();

        File();
    }

    private void File()
    {
        foreach (var eddies in this.bySquare) eddies.Clear();

        foreach (var eddy in this.all)
        {
            FiledEddy filed = new(eddy, this.world.Rules);
            foreach (var square in this.grid.Near(eddy.Centre, eddy.Radius * Eddy.OuterEdge(this.world.Rules)))
            {
                if (eddy.CouldReach(square.Corner, this.grid.SquareSize, this.world.Rules)) this.bySquare[IndexOf(square)].Add(filed);
            }
        }
    }

    private int IndexOf(GridSquare square) => (square.Row * this.grid.Columns) + square.Column;

    // How they move the water.

    /// <summary>
    /// How fast they move the water at <paramref name="position"/> between them, in world units per second.
    /// </summary>
    public Vector2 FlowAt(Vector2 position)
    {
        var flow = Vector2.Zero;
        foreach (var eddy in this.bySquare[IndexOf(this.grid.At(position))]) flow += eddy.FlowAt(position, this.millis, this.world.Rules);

        return flow;
    }

    // Beginning.

    /// <summary>
    /// How many places to try before giving up on an eddy, since not every place among dense plants has room for one.
    /// </summary>
    private const int Tries = 8;

    /// <summary>
    /// Has as many begin as it takes for there to be about <see cref="WorldRules.EddyAmount"/> of them, in random places among dense plants. The more crowded a
    /// place is, the likelier it is to go without, and the weaker any there is.
    /// </summary>
    private void Begin()
    {
        var rules = this.world.Rules;
        var dense = this.grid.Squares.Where(square => square.PlantDensity >= rules.EddyPlantCover).ToList();
        if (dense.Count == 0) return;

        var area = dense.Count * this.grid.SquareSize * this.grid.SquareSize;
        var due = rules.EddyAmount * area / 1000 / rules.EddyDuration;
        var count = (int)due + (this.world.Randomness.Chance(due % 1) ? 1 : 0);

        for (var i = 0; i < count; i++)
        {
            for (var tries = 0; tries < Tries; tries++)
            {
                if (TryCreate(this.world.Randomness.Pick(dense)) is not { } eddy) continue;

                // Without trying anywhere else, or those that crowds stop would only begin where it isn't crowded.
                var liveliness = GetLiveliness(eddy.Centre);
                if (this.world.Randomness.Chance(liveliness)) this.all.Add(eddy with { Vigour = eddy.Vigour * liveliness });
                break;
            }
        }
    }

    /// <summary>
    /// How strong an eddy that begins somewhere is, and how likely to begin at all, compared with where there's nobody: see <see cref="WorldRules.EddyHalvingCrowd"/>.
    /// </summary>
    private float GetLiveliness(Vector2 position)
    {
        var (rules, size) = (this.world.Rules, this.grid.SquareSize);
        var home = this.grid.At(position);

        var (things, squares) = (0, 0);
        foreach (var square in this.grid.Near(position, rules.EddyCrowdReach))
        {
            var middle = square.Corner + new Vector2(size / 2);
            if (square != home && Torus.Offset(position, middle).Length() > rules.EddyCrowdReach) continue;

            things += square.Things.Count;
            squares++;
        }

        var crowd = 1000 * things / (squares * size * size);
        return float.Exp2(-crowd / rules.EddyHalvingCrowd);
    }

    /// <summary>
    /// An eddy centred somewhere in a square, or null if there isn't room there among the plants for the size it would have been.
    /// </summary>
    private Eddy? TryCreate(GridSquare square)
    {
        var (rules, random) = (this.world.Rules, this.world.Randomness);

        var centre = square.Corner + (new Vector2(random.NextSingle(), random.NextSingle()) * this.grid.SquareSize);
        var radius = random.NextBetween(rules.EddyMinRadius, rules.EddyMaxRadius);
        if (OverlapsAnother(centre, radius)) return null;

        var isClockwise = random.Chance((1 + (rules.EddyAgreement * SenseNear(centre))) / 2);
        var sense = isClockwise ? 1 : -1;

        // Round the circle the way the water would go, from the place furthest out from the middle of the thicket.
        const float step = float.Tau / Steps;
        var inwards = TowardsMiddle(centre);
        var outermost = float.Atan2(-inwards.Y, -inwards.X);

        var isGood = new bool[Steps];
        for (var i = 0; i < Steps; i++) isGood[i] = HasRoom(centre, radius, outermost + (i * step * sense), 1 - rules.EddyBreadth, this.roomToBegin);

        var isWhole = radius <= rules.EddyWholeRadius && isGood.All(good => good) && HasRoom(centre, this.roomToBegin);

        var (start, sweep) = (0f, float.Tau);
        if (!isWhole)
        {
            var mustTurnInwards = random.Chance(rules.EddyInwardness);
            var (first, length) = mustTurnInwards
                ? LongestRun(isGood, -StepsIn(rules.EddyOutwardStart), StepsIn(rules.EddyInwardTurn * random.NextBetween(0.7f, 1)))
                : LongestRun(isGood, 0, (2 * Steps) - 1);

            var most = (length - 1) * step;
            sweep = float.Min(most, float.DegreesToRadians(rules.EddyLongestArc));
            if (sweep <= 0 || sweep < float.DegreesToRadians(rules.EddyShortestArc)) return null;

            // If it's cut short, one that turns inwards keeps its end, since that's the part that does.
            var turned = (first * step) + ((most - sweep) * (mustTurnInwards ? 1 : random.NextSingle()));
            if (mustTurnInwards && turned + sweep < LeastInwardTurn) return null;

            start = outermost + (turned * sense);
        }

        return new(
            centre,
            radius,
            isClockwise,
            start,
            sweep,
            isWhole,
            random.NextBetween(0.5f, 1.5f),
            this.millis,
            rules.EddyDuration * random.NextBetween(0.5f, 1.5f));
    }

    /// <summary>
    /// Which way the eddies near somewhere go on the whole, the nearest counting most: from 1 if they're all clockwise to -1 if they're all
    /// anticlockwise.
    /// </summary>
    private float SenseNear(Vector2 position)
    {
        var (total, weights) = (0f, 0f);
        foreach (var eddy in this.all)
        {
            var weight = 1 - (Torus.Offset(position, eddy.Centre).Length() / this.world.Rules.EddyAgreementReach);
            if (weight <= 0) continue;

            total += weight * eddy.Sense;
            weights += weight;
        }

        return weights > 0 ? total / weights : 0;
    }

    /// <summary>
    /// Whether an eddy would overlap one there is already by more than <see cref="WorldRules.EddyOverlap"/> allows. Those already fading out
    /// don't count, so that others can take over from them.
    /// </summary>
    private bool OverlapsAnother(Vector2 centre, float radius)
        => this.all.Any(eddy => !eddy.IsFadingAt(this.millis) && Torus.Offset(centre, eddy.Centre).Length() < (radius + eddy.Radius) * (1 - this.world.Rules.EddyOverlap));

    /// <summary>
    /// How far past the place furthest out an arc that turns inwards has to go, in radians, so that the water really is heading inwards by the end.
    /// </summary>
    private const float LeastInwardTurn = float.Pi / 3;

    /// <summary>
    /// The way from somewhere to the middle of the thicket round it, going by all that's within <see cref="WorldRules.EddyInwardReach"/>.
    /// </summary>
    private Vector2 TowardsMiddle(Vector2 position)
    {
        var (total, count) = (Vector2.Zero, 0);
        foreach (var square in this.grid.Near(position, this.world.Rules.EddyInwardReach))
        {
            if (square.PlantDensity < this.world.Rules.EddyPlantCover) continue;

            var offset = Torus.Offset(position, square.Corner + new Vector2(this.grid.SquareSize / 2));
            if (offset.Length() > this.world.Rules.EddyInwardReach) continue;

            total += offset;
            count++;
        }

        return count > 0 ? total / count : Vector2.Zero;
    }

    private static int StepsIn(float degrees) => (int)(degrees * Steps / 360);

    /// <summary>
    /// The longest run of places that are good from one place round a circle to another, never more than all of them. Places are counted on
    /// past the last of them, and back before the first.
    /// </summary>
    private static (int First, int Length) LongestRun(bool[] isGood, int from, int to)
    {
        var (first, longest, length) = (from, 0, 0);
        for (var i = from; i <= to && longest < isGood.Length; i++)
        {
            length = isGood[(i + isGood.Length) % isGood.Length] ? length + 1 : 0;
            if (length > longest) (first, longest) = (i - length + 1, length);
        }

        return (first, longest);
    }

    // Staying among plants.

    /// <summary>
    /// How many places round a circle to look at.
    /// </summary>
    private const int Steps = 48;

    /// <summary>
    /// How dense plants are at the least within <see cref="WorldRules.EddyMargin"/> of the middle of each square, for places an eddy can begin.
    /// </summary>
    private readonly float[] roomToBegin = new float[grid.Squares.Count];

    /// <summary>
    /// The same within half as far, for places one can carry on, so that it doesn't end over a plant or two at the edge.
    /// </summary>
    private readonly float[] roomToStay = new float[grid.Squares.Count];

    /// <remarks>
    /// All round, rather than only the way the water would go, because the ground just past the last of the plants still counts as dense, being
    /// near them.
    /// </remarks>
    private void WorkOutRoom()
    {
        var margin = this.world.Rules.EddyMargin;

        foreach (var (i, square) in this.grid.Squares.Index())
        {
            var middle = square.Corner + new Vector2(this.grid.SquareSize / 2);
            this.roomToStay[i] = LeastDensity(middle, margin / 2, square.PlantDensity);
            this.roomToBegin[i] = LeastDensity(middle, margin, this.roomToStay[i]);
        }
    }

    /// <summary>
    /// How dense plants are where they're least dense, out of so far away in each of eight directions, and <paramref name="least"/>.
    /// </summary>
    private float LeastDensity(Vector2 position, float distance, float least)
    {
        const int directions = 8;
        for (var i = 0; i < directions && least > 0; i++)
        {
            var (sin, cos) = float.SinCos(i * float.Tau / directions);
            least = float.Min(least, this.grid.PlantDensityAt(position + (new Vector2(cos, sin) * distance)));
        }

        return least;
    }

    private bool HasRoom(Vector2 position, float[] room) => room[IndexOf(this.grid.At(position))] >= this.world.Rules.EddyPlantCover;

    /// <summary>
    /// Whether there's room among the plants at an angle round a circle, from as far out as an eddy reaches in as far as <paramref name="inner"/> of its radius.
    /// </summary>
    private bool HasRoom(Vector2 centre, float radius, float angle, float inner, float[] room)
    {
        var (sin, cos) = float.SinCos(angle);
        var edge = new Vector2(cos, sin) * radius;

        return HasRoom(centre + (edge * Eddy.OuterEdge(this.world.Rules)), room) && HasRoom(centre + edge, room) && HasRoom(centre + (edge * inner), room);
    }

    /// <summary>
    /// Whether an eddy still has the plants it needs.
    /// </summary>
    private bool CanStay(Eddy eddy)
    {
        var steps = int.Max(2, (int)float.Ceiling(Steps * eddy.Sweep / float.Tau));
        for (var i = 0; i <= steps; i++)
        {
            var angle = eddy.Start + (eddy.Sweep * i / steps * eddy.Sense);
            if (!HasRoom(eddy.Centre, eddy.Radius, angle, eddy.InnerEdge(this.world.Rules), this.roomToStay)) return false;
        }

        return true;
    }
}
