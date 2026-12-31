using Application.Abstractions.Messaging;
using Modules.Budgeting.Contracts.Progress;

namespace Modules.Budgeting.Application.Progress.GetByUserId;

public sealed record GetProgressQuery(Guid UserId) : IQuery<ProgressResponse>;
