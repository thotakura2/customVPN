using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using customVPN.Views;
using customVPN.Models;

namespace customVPN.Services
{
    public class NotificationService : INotificationService
    {
        private readonly object _sync = new object();
        private readonly Queue<NotificationRequest> _queue = new Queue<NotificationRequest>();
        private readonly List<ToastWindow> _active = new List<ToastWindow>();
        private readonly int _maxDisplayed = 3;

        public Task<string?> ShowAsync(string title, string message, TimeSpan? duration = null, ToastAction[]? actions = null)
        {
            duration ??= TimeSpan.FromSeconds(4);
            var req = new NotificationRequest(title, message, duration.Value, actions);

            lock (_sync)
            {
                _queue.Enqueue(req);
                TryShowNext();
            }

            return req.Task.Task;
        }

        private void TryShowNext()
        {
            Application.Current.Dispatcher.InvokeAsync(() =>
            {
                lock (_sync)
                {
                    while (_active.Count < _maxDisplayed && _queue.Count > 0)
                    {
                        var req = _queue.Dequeue();
                        var wnd = CreateToastWindow(req);
                        _active.Add(wnd);

                        // Position stacked toasts from bottom-right
                        var workArea = SystemParameters.WorkArea;
                        double right = workArea.Right - 16;
                        double bottom = workArea.Bottom - 16;

                        // shift up for each active toast except current
                        for (int i = 0; i < _active.Count - 1; i++)
                        {
                            bottom -= _active[i].Height + 8;
                        }

                        wnd.Left = Math.Max(0, right - wnd.Width);
                        wnd.Top = Math.Max(0, bottom - wnd.Height - ((_active.Count - 1) * 8));

                        wnd.Show();
                    }
                }
            }, DispatcherPriority.Normal);
        }

        private ToastWindow CreateToastWindow(NotificationRequest req)
        {
            var wnd = new ToastWindow(req.Title, req.Message, req.Duration, req.Actions);

            wnd.ActionClicked += (s, id) =>
            {
                req.Task.TrySetResult(id);
                CloseAndRemove(wnd);
            };

            wnd.Dismissed += (s, _) =>
            {
                req.Task.TrySetResult(null);
                CloseAndRemove(wnd);
            };

            wnd.Closed += (s, e) =>
            {
                // ensure removal and show next
                Application.Current.Dispatcher.Invoke(() => CloseAndRemove(wnd));
            };

            return wnd;
        }

        private void CloseAndRemove(ToastWindow wnd)
        {
            lock (_sync)
            {
                if (_active.Contains(wnd)) _active.Remove(wnd);
                try { if (wnd.IsVisible) wnd.Close(); } catch { }
                // reposition remaining
                var workArea = SystemParameters.WorkArea;
                double right = workArea.Right - 16;
                double bottom = workArea.Bottom - 16;
                for (int i = 0; i < _active.Count; i++)
                {
                    var w = _active[i];
                    var top = bottom - w.Height - (i * 8);
                    w.Left = Math.Max(0, right - w.Width);
                    w.Top = Math.Max(0, top - w.Height);
                }

                TryShowNext();
            }
        }

        private class NotificationRequest
        {
            public string Title { get; }
            public string Message { get; }
            public TimeSpan Duration { get; }
            public ToastAction[]? Actions { get; }
            public TaskCompletionSource<string?> Task { get; } = new TaskCompletionSource<string?>();

            public NotificationRequest(string title, string message, TimeSpan duration, ToastAction[]? actions)
            {
                Title = title; Message = message; Duration = duration; Actions = actions;
            }
        }
    }
}
