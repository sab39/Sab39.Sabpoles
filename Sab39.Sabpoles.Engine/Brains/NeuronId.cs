namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// What a neuron is called, which says how it came to exist: see "Neuron names" in
/// Docs/how-it-works.md. An eye has a name of the same kind, though it's its rods and cones that are
/// neurons.
/// </summary>
/// <remarks>
/// Built up in postfix notation, so a name is unique within a brain, and the same thing happening in
/// two brains gives the same name, which is what lets parents' brains be matched up:
/// <list type="bullet">
/// <item><c>mov</c>: three lowercase letters are a built-in input or output.</item>
/// <item><c>fixmov1N</c>: the first neuron formed on the connection from <c>fix</c> to <c>mov</c>.</item>
/// <item><c>nostrn1X</c>, <c>pltsat1D</c>, <c>pltsat1H</c>, <c>pltsat1L</c>: the first multiplying neuron formed on a
/// connection, and the first that goes by change, takes the highest and takes the lowest. See <see cref="NeuronOperator"/>.</item>
/// <item><c>fixmov1NA</c>: one half of that, split in two. An eye splits the same way.</item>
/// <item><c>2E</c>: the second eye. <c>2ER</c> is its rods, and <c>2E1C</c> its first cone, which splits into <c>2E1CA</c> and <c>2E1CB</c>.</item>
/// </list>
/// </remarks>
public readonly record struct NeuronId(string Name)
{
    /// <summary>
    /// The names of the two halves this splits into.
    /// </summary>
    public (NeuronId First, NeuronId Second) Halves => (new($"{Name}A"), new($"{Name}B"));

    /// <summary>
    /// What this is a half of. Only for something that's been split.
    /// </summary>
    public NeuronId Whole => new(Name[..^1]);

    /// <summary>
    /// What this was before it was ever split: itself, if it never was.
    /// </summary>
    public NeuronId Root => new(Name.TrimEnd('A', 'B'));

    /// <summary>
    /// What this would be called if nothing in its name had ever been split.
    /// </summary>
    /// <remarks>
    /// So the same for both halves of anything, and for the rods or cones of both halves of an eye. No
    /// other letter in a name is an A or a B.
    /// </remarks>
    public string Unsplit => Name.Replace("A", "").Replace("B", "");

    /// <summary>
    /// What it does with what comes into it. Only a hidden neuron's name can say anything but the ordinary.
    /// </summary>
    public NeuronOperator Operator
        => Root.Name[^1] switch
        {
            'X' => NeuronOperator.Multiply,
            'D' => NeuronOperator.Change,
            'H' => NeuronOperator.Highest,
            'L' => NeuronOperator.Lowest,
            _ => NeuronOperator.Add,
        };

    /// <summary>
    /// Whether this came from <paramref name="other"/> by splitting alone, however many times.
    /// </summary>
    public bool IsSplitFrom(NeuronId other)
        => Name.Length > other.Name.Length
            && Name.StartsWith(other.Name, StringComparison.Ordinal)
            && Name.AsSpan(other.Name.Length).IndexOfAnyExcept('A', 'B') < 0;

    /// <summary>
    /// Whether <paramref name="name"/>, which starts with a number, is this name or any part of it.
    /// </summary>
    public bool Mentions(string name)
    {
        for (var at = Name.IndexOf(name, StringComparison.Ordinal); at >= 0; at = Name.IndexOf(name, at + 1, StringComparison.Ordinal))
        {
            // Not 1E in 11E.
            if (at == 0 || !char.IsAsciiDigit(Name[at - 1])) return true;
        }

        return false;
    }

    /// <summary>
    /// The connection this formed on, before any splitting, or null if it didn't form on one.
    /// </summary>
    public (NeuronId From, NeuronId To)? FormedOn => Parse()?.FormedOn;

    /// <summary>
    /// What this is the name of, or null if it isn't a name at all.
    /// </summary>
    public NeuronNameKind? Kind => Parse()?.Kind;

    public override string ToString() => Name;

    private readonly record struct Part(string Name, NeuronNameKind Kind, (NeuronId From, NeuronId To)? FormedOn = null);

    private Part? Parse()
    {
        Stack<Part> parts = [];

        for (var i = 0; i < Name.Length;)
        {
            var letter = Name[i];

            if (char.IsAsciiLetterLower(letter))
            {
                if (i + 3 > Name.Length || Name.AsSpan(i, 3).ContainsAnyExceptInRange('a', 'z')) return null;

                parts.Push(new(Name.Substring(i, 3), NeuronNameKind.BuiltIn));
                i += 3;
                continue;
            }

            var start = i;
            if (letter is >= '1' and <= '9')
            {
                while (i < Name.Length && char.IsAsciiDigit(Name[i])) i++;
                if (i == Name.Length) return null;
            }

            var isNumbered = i > start;
            var symbol = Name[i++];
            var suffix = Name[start..i];

            if (symbol == 'E' && isNumbered)
            {
                parts.Push(new(suffix, NeuronNameKind.Eye));
                continue;
            }

            if (!parts.TryPop(out var last)) return null;

            switch (symbol, isNumbered)
            {
                case ('N' or 'X' or 'D' or 'H' or 'L', true):
                    if (last.Kind is NeuronNameKind.Eye || !parts.TryPop(out var from) || from.Kind is NeuronNameKind.Eye) return null;

                    parts.Push(new($"{from.Name}{last.Name}{suffix}", NeuronNameKind.Hidden, (new(from.Name), new(last.Name))));
                    break;

                case ('R', false) or ('C', true) when last.Kind is NeuronNameKind.Eye:
                    parts.Push(new($"{last.Name}{suffix}", NeuronNameKind.Sensor));
                    break;

                // Anything but a built-in or an eye's rods.
                case ('A' or 'B', false) when last.Kind is not NeuronNameKind.BuiltIn && !last.Name.EndsWith('R'):
                    parts.Push(last with { Name = $"{last.Name}{suffix}" });
                    break;

                default: return null;
            }
        }

        return parts.Count == 1 ? parts.Peek() : null;
    }
}

/// <summary>
/// What a <see cref="NeuronId"/> can be the name of: an input or output every brain has, a whole eye,
/// an eye's rods or one of its cones, or a neuron between the inputs and the outputs.
/// </summary>
public enum NeuronNameKind { BuiltIn, Eye, Sensor, Hidden }

/// <summary>
/// What a neuron does with what comes into it, before squashing it with a tanh.
/// </summary>
/// <remarks>
/// Whichever it is, splitting anything that feeds it leaves what it outputs as it was.
/// </remarks>
public enum NeuronOperator
{
    /// <summary>
    /// Adds it all up. The ordinary kind, <c>N</c>.
    /// </summary>
    Add,

    /// <summary>
    /// Multiplies what comes from the neuron it formed after by one plus everything else, <c>X</c>.
    /// </summary>
    /// <remarks>
    /// So with nothing else coming in it's the same as an ordinary one, and a weak connection from
    /// something else only changes it a little. A connection of -1 from <c>fix</c> cancels the one, for
    /// multiplying by only what else comes in.
    /// </remarks>
    Multiply,

    /// <summary>
    /// Adds it all up and takes away the recent average of that, <c>D</c>, so that it goes by how it's
    /// changing: 0 for anything that stays the same. See <see cref="FixedForNow.ChangeMemory"/>.
    /// </summary>
    Change,

    /// <summary>
    /// Takes only the highest of what comes in, <c>H</c>.
    /// </summary>
    /// <remarks>
    /// With only one thing coming in it's the same as an ordinary one. A connection from <c>off</c> as well stops it
    /// going below 0. What comes from halves of the same thing is added up first, since each only passes on half as much.
    /// </remarks>
    Highest,

    /// <summary>
    /// Takes only the lowest of what comes in, <c>L</c>, in the same way as <see cref="Highest"/>.
    /// </summary>
    Lowest,
}
