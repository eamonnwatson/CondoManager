using CondoScope.Domain.Entities;
using FluentResults;

namespace CondoScope.Application.Common.Interfaces;

public interface IOwnersRepository
{
    Task<Result<Owner>> AddAsync(Owner owner, CancellationToken token);
    Task<Result<IReadOnlyList<Owner>>> GetAllAsync(CancellationToken token);
    Task<Result<Owner>> GetByIdAsync(Ulid ownerId, CancellationToken token);
    Task<Result<Owner>> UpdateAsync(Owner owner, CancellationToken token);
    Task<Result> DeleteAsync(Owner owner, CancellationToken token);
}
