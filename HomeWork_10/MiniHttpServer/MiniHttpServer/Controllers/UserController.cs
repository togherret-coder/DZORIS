using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Data;
using MiniHttpServer.Models;
using MiniHttpServer.ORM;

namespace MiniHttpServer.Controllers
{
    [Controller]
    public class UserController : BaseController
    {
        [Get]
        public async Task<IHttpResult> List()
        {
            IOrmContext orm = new OrmContext(ConfigurationManager.Instance.Settings.ConnectionString);
            var users = await orm.GetAllAsync<User>("Users");
            return Page("User/List.html", new { Users = users });
        }

        [Get]
        public async Task<IHttpResult> ListAdo()
        {
            var database = new DatabaseConnection(ConfigurationManager.Instance.Settings.ConnectionString);
            var users = await database.GetUsersAsync();
            return Page("User/List.html", new { Users = users });
        }

        [Get]
        [Authorize]
        public IHttpResult Profile()
        {


            var model = new
            {
                User = new
                {
                    Name = "student",
                    Age = 20,
                    Email = "student@example.com",
                    HasAge = true,
                    IsActive = true
                },



                Friends = new[]
                {
                    new
                    {
                        Name = "Максим",
                        IsActive = true,
                        Hobbies = new[] { "Гитара", "Футбол" }
                    },
                    new
                    {
                        Name = "Анна",
                        IsActive = false,
                        Hobbies = new[] { "Рисование", "Музыка" }
                    }
                }

            };
            
            return Page("User/Profile.html", model);


        }
    }
}
