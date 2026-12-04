namespace ByTheBook
{
    /// <summary>Why the traveler says they want to enter Highspire.</summary>
    public enum Purpose
    {
        Visit,
        Work,
        Study,
        Kin
    }

    /// <summary>The Writ of Passage the traveler carries. None means they have no writ.</summary>
    public enum WritType
    {
        None,
        Wayfarer,
        Labor,
        Scholar,
        Kin
    }

    /// <summary>The traveler's people, as written on their Traveler's Seal.</summary>
    public enum Race
    {
        Human,
        Elf,
        Dwarf,
        HalfOrc
    }

    /// <summary>The stamp the player puts on the file.</summary>
    public enum Decision
    {
        Approve,
        Deny
    }
}
