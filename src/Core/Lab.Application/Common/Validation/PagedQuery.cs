using FluentValidation;

namespace Lab.Application.Common.Validation
{
    // Lambi list thodi-thodi: Skip chhodo, Take lo
    public interface IPagedQuery
    {
        string? Text { get; }
        int Skip { get; }
        int Take { get; }
    }

    public abstract class PagedQueryValidator<T> : AbstractValidator<T> where T : IPagedQuery
    {
        protected PagedQueryValidator()
        {
            RuleFor(x => x.Text).MaximumLength(100).WithMessage("Search must be 100 characters or fewer");
            RuleFor(x => x.Skip).GreaterThanOrEqualTo(0).WithMessage("Skip can't be negative");
            RuleFor(x => x.Take).InclusiveBetween(1, 100).WithMessage("Take must be from 1 to 100");
        }
    }
}
