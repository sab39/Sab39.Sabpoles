namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// What a new organ has to go on.
/// </summary>
/// <param name="Type">The type of organ it is.</param>
/// <param name="Id">What the organ's ID is.</param>
/// <param name="Parent">The organ it's part of, or null for the <see cref="SabpoleBody"/>, which isn't part of any.</param>
public sealed record OrganContext(IOrganType Type, OrganId Id, IOrgan? Parent);
