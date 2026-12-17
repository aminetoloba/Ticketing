using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ticketing.Application.Common;

public static class Roles
{
    public const string User = "User";
    public const string Staff = "Staff";
    public const string Admin = "Admin";
    public const string SuperAdmin = "SuperAdmin";

    public static readonly string[] All = { User, Staff, Admin, SuperAdmin };
}
