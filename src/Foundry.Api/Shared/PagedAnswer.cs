using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace Foundry.Api.Shared;

/// <summary>
/// An answer whose list came by pages (#1070): the answer as the use case gives it, its list cut to the rows of the page, with
/// <c>page</c> beside its fields. The same answer stays whole where a write gives it back.
/// </summary>
internal sealed record PagedAnswer<TAnswer>(TAnswer Answer, PageView Page) : IResult
{
    public Task ExecuteAsync(HttpContext httpContext)
    {
        var json = httpContext.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        var written = JsonSerializer.SerializeToNode(Answer, (JsonTypeInfo<TAnswer>)json.GetTypeInfo(typeof(TAnswer)))!.AsObject();
        written.Add("page", JsonSerializer.SerializeToNode(Page, (JsonTypeInfo<PageView>)json.GetTypeInfo(typeof(PageView))));
        httpContext.Response.ContentType = "application/json; charset=utf-8";
        return httpContext.Response.WriteAsync(written.ToJsonString(json), httpContext.RequestAborted);
    }
}

/// <summary>
/// The page a request may ask of an answer that is a list alone, with no field to tell the page: the whole list when it names neither
/// <c>page</c> nor <c>size</c>. A page with fewer rows than asked is the last one.
/// </summary>
internal sealed record PagingIfAsked(Paging? Asked)
{
    public static async ValueTask<PagingIfAsked?> BindAsync(HttpContext context) =>
        new(context.Request.Query.ContainsKey("page") || context.Request.Query.ContainsKey("size") ? await Paging.BindAsync(context) : null);

    public IReadOnlyList<TRow> Cut<TRow>(IReadOnlyList<TRow> rows) => Asked is null ? rows : Asked.Cut(rows).Rows;
}
