namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// What a new mutation has to go on.
/// </summary>
/// <param name="Id">What the mutation's ID will be.</param>
/// <param name="Existing">The mutations the sabpole it's happening to already has.</param>
public sealed record MutationContext(MutationId Id, MutationSet Existing);
