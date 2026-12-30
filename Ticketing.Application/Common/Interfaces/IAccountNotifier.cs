using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ticketing.Application.Common.Interfaces;

public interface IAccountNotifier
{
    Task SendEmailConfirmationAsync(
        Guid userId, string email, string token, CancellationToken cancellationToken = default);
    Task SendPasswordResetAsync(
        Guid userId, string email, string token, CancellationToken cancellationToken = default);
}
