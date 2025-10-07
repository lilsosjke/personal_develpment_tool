namespace Domain.Notes;

public sealed record NoteCategory(string Value)
{
    public static readonly NoteCategory Personal = new("Personal");
    public static readonly NoteCategory Work = new("Work");
    public static readonly NoteCategory Learning = new("Learning");
    public static readonly NoteCategory Ideas = new("Ideas");

    public static readonly List<NoteCategory> All = [Personal, Work, Learning, Ideas];

    public static bool IsValid(string category)
    {
        return All.Any(c => c.Value.Equals(category, StringComparison.OrdinalIgnoreCase));
    }

    public static implicit operator string(NoteCategory category) => category.Value;
    public static implicit operator NoteCategory(string value) => new(value);
}