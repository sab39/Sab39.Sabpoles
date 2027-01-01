using System.Runtime.CompilerServices;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// The type of organ that a sense of smell is, which smells just before its sabpole's brain steps, once for both of its receptors.
/// </summary>
public sealed class ScentOrganType<TScent> : OrganType<TScent>, ISensingOrganType
    where TScent : ScentOrganBase, IScentOrgan<TScent>
{
    public void Sense(Sabpole sabpole, IReadOnlyList<IOrgan> organs)
    {
        var seconds = 1 / sabpole.World.Get<BrainSettings>().BrainStepsPerSecond;

        // They can only be of this type, and checking that takes a noticeable part of all the time there is.
        for (var i = 0; i < organs.Count; i++) Unsafe.As<ScentOrganBase>(organs[i]).Smell(sabpole, seconds);
    }
}
