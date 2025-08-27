using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Talabat.Core.Entities.Identity;

namespace Talabat_APIs.Extensions
{
    public static class UserManagerExtension
    {        
        public static async Task<AppUser> FindUserWithAddressAsync(this UserManager<AppUser> userManager, ClaimsPrincipal User/*string email*/)
        {
            var email = User.FindFirstValue(ClaimTypes.Email);

            var user  = await userManager.Users.Include(u => u.Address).SingleOrDefaultAsync(u=>u.Email==email);

            return user;
        }
    }
}
