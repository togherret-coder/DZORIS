using MiniHttpServer.Framework.Controllers;
using System;
using MiniHttpServer.Services.Authentication;
using System.Threading.Tasks;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Services;

namespace MiniHttpServer.Controllers
{
    [Controller]
    public class AuthController : BaseController
    {
        [Post]
        public IHttpResult Login(string login, string password)
        {
            if (login != "student" || password != "test123")
                return Json(new { Success = false, Message = "Неверный логин или пароль" }, 401);

            SessionService.RemoveSession(Context.Request.Cookies["sessionId"]?.Value);
            string id = SessionService.CreateSession(1);
            SetHttpOnlyCookie("sessionId", id, DateTime.UtcNow.Add(UserSessionService.Lifetime));
            return Json(new { Success = true, Message = "Вход выполнен" });
        }

        [Post]
        public IHttpResult Logout()
        {
            SessionService.RemoveSession(Context.Request.Cookies["sessionId"]?.Value);
            SetHttpOnlyCookie("sessionId", string.Empty, DateTime.UtcNow.AddDays(-1));
            return Json(new { Success = true, Message = "Выход выполнен" });
        }

        private readonly IEmailService _emailService;

        public AuthController()
        {
            _emailService = new EmailService();
        }

        [Post]

        public async Task<IHttpResult> SendEmail(
    string email,
    string message)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(message))
            {
                return Json(new
                {
                    Error = "email and message are required"
                }, 400);
            }

            try
            {
                await _emailService.SendEmailAsync(
                    email, message);

                return Json(new
                {
                    Message = "Email sent successfully!"
                }, 200);
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Ошибка отправки письма: {ex}");

                return Json(new
                {
                    Error = "email service unavailable"
                }, 502);
            }
        }

    }
}
