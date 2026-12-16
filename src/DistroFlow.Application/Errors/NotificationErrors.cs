using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class NotificationErrors
{
    public static readonly Error NotFound = Error.NotFound("Notification not found.");
}
