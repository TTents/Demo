using System.Collections.Generic;

namespace Acme.BookStore.Persons;

public class PagedResultDto<T>
{
    public int TotalCount { get; set; }
    public List<T> Items { get; set; }

    public PagedResultDto()
    {
        Items = new List<T>();
    }

    public PagedResultDto(int totalCount, List<T> items)
    {
        TotalCount = totalCount;
        Items = items;
    }
}
