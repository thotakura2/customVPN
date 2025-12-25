using System;
using System.Threading.Tasks;
using customVPN.Models;

namespace customVPN.Services
{
    public interface INotificationService
    {
        /// <summary>
        /// Shows a transient toast notification. Returns the action id clicked or null if dismissed/timed out.
        /// </summary>
        Task<string?> ShowAsync(string title, string message, TimeSpan? duration = null, ToastAction[]? actions = null);
    }
}
