using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Exams.Commands;

public record DeleteQuestionCommand(Guid Id) : IRequest;

public sealed class DeleteQuestionCommandHandler(IApplicationDbContext db)
    : IRequestHandler<DeleteQuestionCommand>
{
    public async Task Handle(DeleteQuestionCommand request, CancellationToken ct)
    {
        var question = await db.ExamQuestions
            .Include(q => q.Answers)
            .FirstOrDefaultAsync(q => q.Id == request.Id, ct);

        if (question is null)
        {
            throw new NotFoundException("ExamQuestion", request.Id);
        }

        if (question.Answers.Count != 0)
        {
            // If historical answers exist, soft delete
            question.IsActive = false;
        }
        else
        {
            db.ExamQuestions.Remove(question);
        }

        await db.SaveChangesAsync(ct);
    }
}
