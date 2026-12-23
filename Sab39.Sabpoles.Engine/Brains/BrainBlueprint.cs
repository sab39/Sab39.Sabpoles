using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// One connection as inherited: the weight it is born with, and how far learning can easily take it
/// from that.
/// </summary>
/// <remarks>
/// A connection that's listed exists, whatever its weight, and one that isn't doesn't.
/// </remarks>
/// <param name="Plasticity">
/// How far the weight can drift from its birth value before drifting further starts being damped. At
/// zero it never changes at all. See <see cref="Brain.Learn"/>.
/// </param>
public sealed record ConnectionGene(NeuronId From, NeuronId To, float Weight, float Plasticity)
{
    /// <summary>
    /// A connection with the plasticity a founder's of that weight would have.
    /// </summary>
    public static ConnectionGene Create(NeuronId from, NeuronId to, float weight) => new(from, to, weight, StartingPlasticity(weight));

    public static float StartingPlasticity(float weight) => (FixedForNow.DriftDampingFraction * float.Abs(weight)) + FixedForNow.DriftDampingFloor;
}

/// <summary>
/// The brain a sabpole is born with: the neurons between its inputs and outputs, how everything's
/// connected, the weights at birth, and the eyes that feed it.
/// </summary>
/// <remarks>
/// Part of the genome, so it never changes during a life. What learning changes is the running
/// <see cref="Brain"/> built from it.
///
/// The built-in inputs and outputs aren't listed, since every brain has them. A connection can come
/// from anything, outputs included, and go to anything but an input, itself included.
/// </remarks>
public sealed partial class BrainBlueprint
{
    public BrainBlueprint(ImmutableArray<NeuronId> hidden, ImmutableArray<ConnectionGene> connections, ImmutableArray<EyeGene> eyes)
    {
        Hidden = hidden;
        Connections = connections;
        Eyes = eyes;

        Sensors = [.. eyes.SelectMany(eye => eye.Sensors)];
        Neurons = [.. Inputs.BuiltIn, .. Sensors, .. hidden, .. Outputs.All];
    }

    /// <summary>
    /// The neurons between the inputs and the outputs.
    /// </summary>
    public ImmutableArray<NeuronId> Hidden { get; }

    public ImmutableArray<ConnectionGene> Connections { get; }

    public ImmutableArray<EyeGene> Eyes { get; }

    /// <summary>
    /// The inputs its eyes feed, eye by eye.
    /// </summary>
    public ImmutableArray<NeuronId> Sensors { get; }

    /// <summary>
    /// Every neuron it has: the inputs, then the hidden ones, then the outputs.
    /// </summary>
    public ImmutableArray<NeuronId> Neurons { get; }

    /// <summary>
    /// How many of <see cref="Neurons"/>, from the first, are inputs.
    /// </summary>
    public int InputCount => Inputs.BuiltIn.Length + Sensors.Length;

    /// <summary>
    /// The brain the founders are born with: three eyes, three hidden neurons, and only the
    /// connections it uses.
    /// </summary>
    /// <remarks>
    /// <c>fixmov1N</c> drives thrust, its connection from <c>fix</c> set so that the push it gives
    /// exactly balances the water's drag at <see cref="WorldRules.StartingSwimSpeed"/>. So the
    /// founders swim ahead at a steady speed, and every willingness, having nothing connected to it,
    /// sits at average.
    ///
    /// <c>fixtrn1N</c> steers towards whichever side eye sees more plants, so that a founder tends to
    /// follow food rather than swim straight off its island.
    ///
    /// <c>nrgsat1N</c> routes energy to satisfaction, so that even the founders learn something
    /// meaningful: being fed keeps whatever they just changed, and the hungrier they get the less
    /// they keep. Its connection from <c>fix</c> offsets energy's -1 for empty, so an empty sabpole is
    /// merely unsatisfied rather than dissatisfied: dissatisfaction costs energy to learn from, and a
    /// starving sabpole has none to spare. Satisfaction is about 0.43 at half full and 0.52 when
    /// full, so half full is almost as satisfying as full.
    ///
    /// The two side eyes are alike but for which side each is turned to, with a cone tuned to the
    /// plants' green and no rods. A third looks straight ahead with a cone tuned to the founders' own
    /// violet, so it sees other sabpoles and not plants. It feeds the thrust neuron a little, so a
    /// founder swims a bit faster towards another it sees ahead; turning towards one is for
    /// evolution and learning to find.
    ///
    /// Built afresh each time rather than kept, since it depends on rules that a run can change.
    /// </remarks>
    public static BrainBlueprint Starting => CreateStarting();

    private const float StartingEnergyToHidden = 1;
    private const float StartingFixToSatisfactionHidden = 1;
    private const float StartingHiddenToSatisfaction = 0.6f;

    private const float StartingHiddenToThrust = 1;

    // Seeing another sabpole close and dead ahead with the forward eye takes the founders from 5
    // to about 6.2 units a second.
    private const float StartingForwardEyeToThrust = 0.5f;

    // The right eye seeing more pushes the steering neuron up, and the left down; positive turn is
    // clockwise on screen, which is to the right.
    private const float StartingEyeToSteering = 1;
    private const float StartingSteeringToTurn = 1;

    private static BrainBlueprint CreateStarting()
    {
        var left = StartingEye(new("1E"), -WorldRules.FounderEyeTurn, WorldRules.PlantHue);
        var right = StartingEye(new("2E"), WorldRules.FounderEyeTurn, WorldRules.PlantHue);
        var forward = StartingEye(new("3E"), 0, WorldRules.FounderHue);

        NeuronId satisfactionHidden = new("nrgsat1N");
        NeuronId thrustHidden = new("fixmov1N");
        NeuronId steeringHidden = new("fixtrn1N");

        return new(
            [satisfactionHidden, thrustHidden, steeringHidden],
            [
                ConnectionGene.Create(Inputs.Energy, satisfactionHidden, StartingEnergyToHidden),
                ConnectionGene.Create(Inputs.Fix, satisfactionHidden, StartingFixToSatisfactionHidden),
                ConnectionGene.Create(satisfactionHidden, Outputs.Satisfaction, StartingHiddenToSatisfaction),
                ConnectionGene.Create(Inputs.Fix, thrustHidden, startingFixToThrustHidden),
                ConnectionGene.Create(forward.Sensors[1], thrustHidden, StartingForwardEyeToThrust),
                ConnectionGene.Create(thrustHidden, Outputs.Thrust, StartingHiddenToThrust),
                ConnectionGene.Create(left.Sensors[1], steeringHidden, -StartingEyeToSteering),
                ConnectionGene.Create(right.Sensors[1], steeringHidden, StartingEyeToSteering),
                ConnectionGene.Create(steeringHidden, Outputs.Turn, StartingSteeringToTurn),
            ],
            [left, right, forward]);
    }

    private static EyeGene StartingEye(NeuronId id, float direction, float coneHue)
    {
        var cone = ConeGenes.Set.Create(gene => gene switch
        {
            _ when gene == ConeGenes.Strength => 1,
            _ when gene == ConeGenes.Hue => coneHue,
            _ when gene == ConeGenes.HueWidth => WorldRules.FounderConeHueWidth,
            _ when ConeGenes.Set.IsDimorphism(gene) => 0.5f,
            _ => throw new InvalidOperationException($"No founding value for {gene.Name}."),
        });

        var eye = EyeGenes.Set.Create(gene => gene switch
        {
            _ when gene == EyeGenes.Direction => direction,
            _ when gene == EyeGenes.FieldOfView => WorldRules.FounderEyeFieldOfView,
            _ when gene == EyeGenes.Range => WorldRules.FounderSightRange,
            _ when gene == EyeGenes.Rods => 0,
            _ when EyeGenes.Set.IsDimorphism(gene) => 0.5f,
            _ => throw new InvalidOperationException($"No founding value for {gene.Name}."),
        });

        return new(id, eye, [new("1C", cone)]);
    }

    /// <summary>
    /// The weight that makes thrust, two tanhs and a weight later, come out at the thrust that holds
    /// <see cref="WorldRules.StartingSwimSpeed"/> against drag with the founders' muscles.
    /// </summary>
    private static float startingFixToThrustHidden
    {
        get
        {
            var acceleration = WorldRules.MaxSwimAcceleration * WorldRules.FounderMuscleStrength;
            var thrust = WorldRules.StartingSwimSpeed * WorldRules.WaterDrag / acceleration;

            return float.Atanh(float.Atanh(thrust) / StartingHiddenToThrust);
        }
    }
}
