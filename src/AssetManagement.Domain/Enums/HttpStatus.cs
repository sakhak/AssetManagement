using System.Net;

namespace AssetManagement.Domain.Enums
{
    public enum HttpStatus
    {
        OK = HttpStatusCode.OK,
        Created = HttpStatusCode.Created,
        BadRequest = HttpStatusCode.BadRequest,
        Unauthorized = HttpStatusCode.Unauthorized,
        Forbidden = HttpStatusCode.Forbidden,
        NotFound = HttpStatusCode.NotFound,
        Conflict = HttpStatusCode.Conflict,
        InternalServerError = HttpStatusCode.InternalServerError,
        NoContent = HttpStatusCode.NoContent
    }
}