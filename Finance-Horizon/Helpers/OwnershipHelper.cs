using FH.Data.Abstractions;
using JC.Core.Models;

namespace Finance_Horizon.Helpers;

public static class OwnershipHelper
{
    public static void ValidateOwnership<T>(this T entity, IUserInfo userInfo)
        where T : IOwnership
    {
        if(!string.Equals(userInfo.UserId, entity.OwnerId, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("You are not authorized to perform this action.");
    }
}