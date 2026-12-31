using Application.Abstractions.Messaging;
using Microsoft.EntityFrameworkCore;
using Modules.Budgeting.Application.Abstractions.Data;
using Modules.Budgeting.Domain.Entities;
using Modules.Budgeting.Domain.Enums;
using Modules.Stocks.Api.Api;
using SharedKernel;

namespace Modules.Budgeting.Application.Orders.GetTriggered;

internal sealed class GetTriggeredOrderIdsQueryHandler(
    IDbContext dbContext,
    IStocksApi stocksApi) : IQueryHandler<GetTriggeredOrderIdsQuery, List<Guid>>
{
    public async Task<Result<List<Guid>>> Handle(GetTriggeredOrderIdsQuery request, CancellationToken cancellationToken)
    {
        // Prices are looked up per ticker, then the database picks the triggered orders. Loading "the oldest N
        // pending orders" instead would let N far-away orders block every newer order from ever filling.
        List<string> tickers = await dbContext.Orders
            .AsNoTracking()
            .Where(o => o.Status == OrderStatus.Pending)
            .Select(o => o.Ticker)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (tickers.Count == 0)
        {
            return new List<Guid>();
        }

        IReadOnlyDictionary<string, decimal> prices = await stocksApi.GetPricesAsync(tickers, cancellationToken);

        var triggered = new List<(Guid Id, DateTime CreatedOnUtc)>();

        foreach ((string ticker, decimal price) in prices)
        {
            var matches = await dbContext.Orders
                .AsNoTracking()
                .Where(o => o.Status == OrderStatus.Pending && o.Ticker == ticker)
                .Where(o =>
                    // Limit buy and stop sell wait for the price to fall; limit sell and stop buy for it to rise.
                    ((o.Type == OrderType.Limit && o.Side == OrderSide.Buy) ||
                     (o.Type == OrderType.Stop && o.Side == OrderSide.Sell))
                        ? price <= o.TriggerPrice
                        : price >= o.TriggerPrice)
                .OrderBy(o => o.CreatedOnUtc)
                .Take(request.BatchSize)
                .Select(o => new { o.Id, o.CreatedOnUtc })
                .ToListAsync(cancellationToken);

            triggered.AddRange(matches.Select(m => (m.Id, m.CreatedOnUtc)));
        }

        return triggered
            .OrderBy(o => o.CreatedOnUtc)
            .Take(request.BatchSize)
            .Select(o => o.Id)
            .ToList();
    }
}
