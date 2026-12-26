using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Controllers;

[Controller]
public class CookieController : BaseController
{
    [Get]
    public IHttpResult Set()
    {
        SetHttpOnlyCookie("testCookie", "HelloWorld", DateTime.UtcNow.AddMinutes(30));
        return Html("<h1>Cookie установлена</h1>");
    }

    [Get]
    public IHttpResult Get() => Json(new { Value = Context.Request.Cookies["testCookie"]?.Value });

    [Get]
    public IHttpResult Delete()
    {
        SetHttpOnlyCookie("testCookie", string.Empty, DateTime.UtcNow.AddDays(-1));
        return Html("<h1>Cookie удалена</h1>");
    }
}
