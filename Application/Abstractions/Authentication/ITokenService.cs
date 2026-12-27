using Domain;

namespace Application.Abstractions.Authentication;

public interface ITokenService
{
    string GenerateToken(ApplicationUser user, IList<string> roles);
}
