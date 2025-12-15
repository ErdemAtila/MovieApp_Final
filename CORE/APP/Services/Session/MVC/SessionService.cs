using Microsoft.AspNetCore.Http;

namespace CORE.APP.Services.Session.MVC
{
    /// <summary>
    /// Concrete implementation of SessionServiceBase for session management.
    /// </summary>
    public class SessionService : SessionServiceBase
    {
        public SessionService(IHttpContextAccessor httpContextAccessor) : base(httpContextAccessor)
        {
        }
    }
}

