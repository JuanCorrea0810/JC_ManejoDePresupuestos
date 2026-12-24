using ManejoDePresupuestos.Models;
using Microsoft.AspNetCore.Identity;

namespace ManejoDePresupuestos.Utilidades
{
    public class GetUserInfo : IGetUserInfo
    {
        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly UserManager<NewIdentityUser> userManager;

        public GetUserInfo(IHttpContextAccessor httpContextAccessor,UserManager<NewIdentityUser> userManager )
        {
            this.httpContextAccessor = httpContextAccessor;
            this.userManager = userManager;
        }

        public  async Task<string> GetId()
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user is null)
            {
                return null;
            }

            return userManager.GetUserId(user);
        }

    }
}
