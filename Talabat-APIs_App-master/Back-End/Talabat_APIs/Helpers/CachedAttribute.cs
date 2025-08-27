using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Text;
using Talabat.Core.Services;

namespace Talabat_APIs.Helpers
{
    public class CachedAttribute : Attribute, IAsyncActionFilter
    {
        private readonly int _timeToLiveInSeconds;

        public CachedAttribute(int timeToLiveInSeconds)
        {
            _timeToLiveInSeconds = timeToLiveInSeconds;
        }
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Ask CLR for creating an Object from "ResponseCacheService" Explicitly
            var responseCacheService = context.HttpContext.RequestServices.GetRequiredService<IResponseCacheService>();

            var cacheKey = GenerateCacheKeyFromRequest(context.HttpContext.Request);

            var response = await responseCacheService.GetCachedResponseAsync(cacheKey);
            // if Response is Caches
            if (!string.IsNullOrEmpty(response))
            {
                var result = new ContentResult()
                {
                    Content = response,
                    ContentType = "application/json",
                    StatusCode = 200,
                };
                context.Result = result;
                return;
            }
            // if Response is Not Caches

            var executedActionContext =  await next.Invoke();// will execute The next Action Filter OR The Action Itself
            if (executedActionContext.Result is OkObjectResult okObjectResult && okObjectResult.Value is not null)
            {
                await responseCacheService.CacheResponseAsync(cacheKey, okObjectResult.Value, TimeSpan.FromSeconds(_timeToLiveInSeconds));
            }

        }
        private string GenerateCacheKeyFromRequest(HttpRequest request)
        {
            //{{Url}}/api/Products?pageIndex=1&pageSize=5$sort=name
            var keyBuilder = new StringBuilder();

            
            keyBuilder.Append(request.Path);
            //pageIndex=1
            //pageSize=5
            //sort=name
            foreach (var (key ,value) in request.Query.OrderBy(x=>x.Key))
            {
                keyBuilder.Append($"|{key}-{value}");
                //api/Products|pageIndex-1
                //api/Products|pageIndex-1|pageSize-5
                //api/Products|pageIndex-1|pageSize-5|sort-name
            }
            return keyBuilder.ToString();
        }
    }
}
