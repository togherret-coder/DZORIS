using MiniHttpServer.HtmlTemplating;
using MiniHttpServer.Framework.Authentication;
using System;
using System.Net;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Controllers
{
    public abstract class BaseController
    {
        protected HttpListenerContext Context { get; private set; } = null!;

        protected IUserSessionService SessionService { get; private set; } = null!;

        public void Initialize(HttpListenerContext context, IUserSessionService sessionService)
        {
            SessionService = sessionService ?? throw new ArgumentNullException(nameof(sessionService));
            Context = context ?? throw new ArgumentNullException(nameof(context));
        }


        // HttpListener.SetCookie может пропускать HttpOnly при сериализации.
        protected void SetHttpOnlyCookie(string name, string value, DateTime expiresUtc)
        {
            string secure = Context.Request.IsSecureConnection ? "; Secure" : "";
            string header = $"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}" +
                $"; Path=/; Expires={expiresUtc:R}; HttpOnly; SameSite=Lax{secure}";
            Context.Response.AppendHeader("Set-Cookie", header);
        }

        protected IHttpResult Html(string html, int statusCode = 200)
        {
            return new HtmlResult(html, statusCode);
        }

        protected IHttpResult Json(object data, int statusCode = 200)
        {
            return new JsonResult(data, statusCode);
        }


        protected IHttpResult Page(
            string templatePath,
            object dataModel)
        {
            IHtmlTemplateRenderer renderer =
                new HtmlTemplateRenderer();

            return new PageResult(
                templatePath,
                dataModel,
                renderer);
        }

    }
}
