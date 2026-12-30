using System.Collections.Immutable;

using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// Which types of mutation can happen in a world, and how likely each is. There's a rule for every type there is, so adding another is all it takes to have one for that.
/// </summary>
[Settings]
public sealed class MutationSettings : IRuleSource
{
    /// <summary>
    /// The types of mutation that can happen here, in the order they get their chances. A saved world keeps the ones it had, so that adding another
    /// to the code doesn't change how it carries on.
    /// </summary>
    public ImmutableArray<IMutationType> Types { get; set; } = MutationTypes.All;

    /// <summary>
    /// The chances that aren't what their types say.
    /// </summary>
    private readonly Dictionary<IMutationType, float> chances = [];

    /// <summary>
    /// The chance of a type of mutation happening to any one organ it applies to in a new child here.
    /// </summary>
    public float GetChance(IMutationType type) => this.chances.TryGetValue(type, out var chance) ? chance : type.Likelihood;

    IEnumerable<RuleDescriptor> IRuleSource.Rules => MutationTypes.All.Select(type => new ChanceRule(type)
    {
        Group = "Chances of mutations",
        Max = 1,
        Summary = $"The chance for a child to {type.Name}, for each organ it has that this can happen to. Low mutability makes it less.",
    });

    private sealed class ChanceRule(IMutationType type) : RuleDescriptor($"{type.Identifier}Chance")
    {
        private readonly IMutationType type = type;

        public override float this[World world]
        {
            get => world.Get<MutationSettings>().GetChance(this.type);
            set => world.Get<MutationSettings>().chances[this.type] = value;
        }
    }
}
