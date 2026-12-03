using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class SchemeErrors
{
    public static readonly Error NotFound = Error.NotFound("Scheme not found.");

    // 400, not 404: the bad id is in the request body, not the URL.
    public static readonly Error ProductNotFound = Error.Validation("ProductId", ["Product not found."]);
}
