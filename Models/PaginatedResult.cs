using System;
using System.Collections.Generic;

public class PaginatedResult<T>
{
    public int TotalRecords { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalRecords / PageSize);
    public int PageSize { get; set; }
    public List<T> Logs { get; set; }
}
