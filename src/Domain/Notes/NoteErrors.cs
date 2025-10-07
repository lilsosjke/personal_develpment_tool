using SharedKernel;

namespace Domain.Notes;

public static class NoteErrors
{
    public static readonly Error TitleTooLong = Error.Failure(
        "Notes.TitleTooLong",
        "Note title cannot exceed 200 characters");

    public static readonly Error ContentEmpty = Error.Failure(
        "Notes.ContentEmpty",
        "Note content cannot be empty");

    public static readonly Error InvalidCategory = Error.Failure(
        "Notes.InvalidCategory",
        "Invalid note category");

    public static Error NotFound(Guid noteId) => Error.NotFound(
        "Notes.NotFound",
        $"The note with Id = '{noteId}' was not found");
}