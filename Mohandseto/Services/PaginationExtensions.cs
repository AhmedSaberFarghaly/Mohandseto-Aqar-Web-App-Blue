using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mohandseto.Services
{
    /// <summary>
    /// One page of results plus the paging state every admin list view renders
    /// (current page, page count, page size, total row count).
    /// </summary>
    public sealed record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalPages, int TotalItems);

    /// <summary>
    /// The page-clamp/count/skip-take sequence below used to be copy-pasted into every
    /// paginated admin list action, each with its own slightly different off-by-one
    /// handling. One shared implementation means a paging bug gets fixed once, and the
    /// EF path awaits <see cref="DbSet{TEntity}.CountAsync"/>/<c>ToListAsync</c> instead
    /// of blocking a thread-pool thread for each query's round trip.
    /// </summary>
    public static class PaginationExtensions
    {
        public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
            this IQueryable<T> query,
            int page,
            int pageSize,
            int minPageSize = 5,
            int maxPageSize = 50,
            CancellationToken cancellationToken = default)
        {
            pageSize = Math.Clamp(pageSize, minPageSize, maxPageSize);
            int totalItems = await query.CountAsync(cancellationToken);
            var (clampedPage, totalPages) = ClampPage(page, pageSize, totalItems);
            var items = await query
                .Skip((clampedPage - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);
            return new PagedResult<T>(items, clampedPage, pageSize, totalPages, totalItems);
        }

        /// <summary>For lists already materialized in memory (e.g. sourced from the CRM), not backed by a queryable database provider.</summary>
        public static PagedResult<T> ToPagedResult<T>(
            this IReadOnlyCollection<T> items,
            int page,
            int pageSize,
            int minPageSize = 5,
            int maxPageSize = 50)
        {
            pageSize = Math.Clamp(pageSize, minPageSize, maxPageSize);
            int totalItems = items.Count;
            var (clampedPage, totalPages) = ClampPage(page, pageSize, totalItems);
            var pageItems = items
                .Skip((clampedPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();
            return new PagedResult<T>(pageItems, clampedPage, pageSize, totalPages, totalItems);
        }

        private static (int Page, int TotalPages) ClampPage(int page, int pageSize, int totalItems)
        {
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (totalPages == 0) return (1, 0);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            return (page, totalPages);
        }

        /// <summary>Every paginated view reads the same four ViewBag entries; set them from one place instead of at each call site.</summary>
        public static void ApplyToViewBag<T>(this PagedResult<T> paged, Controller controller)
        {
            controller.ViewBag.CurrentPage = paged.Page;
            controller.ViewBag.TotalPages = paged.TotalPages;
            controller.ViewBag.PageSize = paged.PageSize;
            controller.ViewBag.TotalItems = paged.TotalItems;
        }
    }
}
