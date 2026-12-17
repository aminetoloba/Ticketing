using Ticketing.Application.Common;

namespace Ticketing.WebApi.Authorization;

public static class Policies
{
    public const string IsEventOwner = "IsEventOwner";
    public const string IsAssignedStaff = "IsAssignedStaff";
    public const string EventCreators = Roles.User + "," + Roles.Admin + "," + Roles.SuperAdmin;
    public const string Buyers = Roles.User;
    public const string TicketHolders = Roles.User + "," + Roles.Admin + "," + Roles.SuperAdmin;
}