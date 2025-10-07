using Domain.Notes;
using FluentValidation;

namespace Application.Notes.Search;

public class SearchNotesQueryValidator : AbstractValidator<SearchNotesQuery>
{
    public SearchNotesQueryValidator()
    {
        RuleFor(q => q.UserId).NotEmpty();

        RuleFor(q => q.SearchTerm)
            .NotEmpty()
            .MinimumLength(2)
            .WithMessage("Search term must be at least 2 characters long");

        RuleFor(q => q.Page)
            .GreaterThan(0)
            .WithMessage("Page must be greater than 0");

        RuleFor(q => q.PageSize)
            .GreaterThan(0)
            .LessThanOrEqualTo(100)
            .WithMessage("Page size must be between 1 and 100");

        RuleFor(q => q.Category)
            .Must(category => string.IsNullOrEmpty(category) || NoteCategory.IsValid(category))
            .WithMessage("Invalid category. Valid categories are: Personal, Work, Learning, Ideas")
            .When(q => !string.IsNullOrEmpty(q.Category));
    }
}