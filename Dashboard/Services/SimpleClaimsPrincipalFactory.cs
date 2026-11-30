using System.Security.Claims;
using DomainLayer.Models.IdentityModuls;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Dashboard.Services
{
    // The shared IdentityStoreDbContext ignores the Claims/Logins/Tokens tables,
    // so the default factory (which reads them) fails. This one only uses
    // data that exists: user info + roles + security stamp.
    public class SimpleClaimsPrincipalFactory : IUserClaimsPrincipalFactory<AppUser>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IdentityOptions _options;

        public SimpleClaimsPrincipalFactory(UserManager<AppUser> userManager, IOptions<IdentityOptions> options)
        {
            _userManager = userManager;
            _options = options.Value;
        }

        public async Task<ClaimsPrincipal> CreateAsync(AppUser user)
        {
            var id = new ClaimsIdentity(
                IdentityConstants.ApplicationScheme,
                _options.ClaimsIdentity.UserNameClaimType,
                _options.ClaimsIdentity.RoleClaimType);

            id.AddClaim(new Claim(_options.ClaimsIdentity.UserIdClaimType, user.Id));
            id.AddClaim(new Claim(_options.ClaimsIdentity.UserNameClaimType, user.UserName ?? user.Email ?? user.Id));

            if (!string.IsNullOrEmpty(user.Email))
                id.AddClaim(new Claim(_options.ClaimsIdentity.EmailClaimType, user.Email));

            if (_userManager.SupportsUserSecurityStamp)
                id.AddClaim(new Claim(_options.ClaimsIdentity.SecurityStampClaimType,
                    await _userManager.GetSecurityStampAsync(user)));

            foreach (var role in await _userManager.GetRolesAsync(user))
                id.AddClaim(new Claim(_options.ClaimsIdentity.RoleClaimType, role));

            return new ClaimsPrincipal(id);
        }
    }
}