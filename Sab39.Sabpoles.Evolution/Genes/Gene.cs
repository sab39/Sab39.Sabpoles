namespace Sab39.Sabpoles.Evolution.Genes;

/// <summary>
/// What a sabpole inherited for one of its genes. It's fixed for life. What the gene is, and so what values it can have, is its <see cref="GeneType"/>.
/// </summary>
/// <param name="Value">The value itself.</param>
/// <param name="Dimorphism">
/// How far, from 0 to 1, a child gets this from one parent picked at random rather than the midpoint of both. It's inherited too.
/// </param>
public readonly record struct Gene(float Value, float Dimorphism = 0.5f);
