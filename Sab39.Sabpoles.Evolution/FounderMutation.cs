using System.Text.Json.Serialization;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// The mutation that every founder has instead of having inherited anything. It's always the same one, and never happens to anything else.
/// </summary>
/// <remarks>
/// It connects what a body has from the start: always willing to eat and to father, and likelier to mother the more plant it's on.
/// </remarks>
public sealed class FounderMutation : IMutation
{
    public static FounderMutation Instance { get; } = new();

    /// <summary>
    /// Only for loading one. Anything else wants <see cref="Instance"/>, though any two are as good as the same.
    /// </summary>
    [JsonConstructor]
    internal FounderMutation() { }

    [JsonIgnore]
    public IMutationType Type => FounderMutationType.Instance;

    [JsonIgnore]
    public MutationId Id => "founder";

    [JsonIgnore]
    public int Sequence => 0;

    [JsonIgnore]
    public OrganId OrganId => SabpoleBody.UniqueId;

    public void ApplyTo(IOrgan organ, BodyBuilder builder)
    {
        builder.Connect(AlwaysOnReceptor.UniqueId, FatherEffector.UniqueId, 3);
        builder.Connect(PlantsReceptor.UniqueId, MotherEffector.UniqueId, 1.5f);
        builder.Connect(AlwaysOnReceptor.UniqueId, MotherEffector.UniqueId, 1.2f);
        builder.Connect(AlwaysOnReceptor.UniqueId, EatEffector.UniqueId, 3);
    }

    /// <summary>
    /// Not registered with the rest, since it never happens by chance.
    /// </summary>
    internal sealed class FounderMutationType : IMutationType
    {
        public static FounderMutationType Instance { get; } = new();

        public string Identifier => "Founder";

        public Type MutationClass => typeof(FounderMutation);

        public string Name => "founder";

        public IMutation? GetMutationFor(MutationContext context) => null;
    }
}
