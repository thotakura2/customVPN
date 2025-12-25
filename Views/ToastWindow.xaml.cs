using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media;
using customVPN.Models;

namespace customVPN.Views
{
    public partial class ToastWindow : Window
    {
        private readonly TimeSpan _duration;
        public event EventHandler<string?>? ActionClicked;
        public event EventHandler? Dismissed;

        public ToastWindow(string title, string message, TimeSpan duration, ToastAction[]? actions = null)
        {
            InitializeComponent();
            TitleText.Text = title;
            MessageText.Text = message;
            _duration = duration;

            // set RenderTransform here
            RootBorder.RenderTransform = new TranslateTransform(20, 0);

            if (actions != null)
            {
                foreach (var a in actions)
                {
                    // create a button with icon + label
                    var btn = new Button { Margin = new Thickness(4, 0, 0, 0), Padding = new Thickness(6, 2, 6, 2), Background = Brushes.Transparent, BorderBrush = Brushes.Transparent };

                    var panel = new StackPanel { Orientation = Orientation.Horizontal };

                    // try to find icon resource by convention: Icon{Id with PascalCase}
                    Image? img = null;
                    try
                    {
                        if (!string.IsNullOrEmpty(a.Id))
                        {
                            var key = "Icon" + (char.ToUpperInvariant(a.Id[0]) + a.Id.Substring(1));
                            if (Application.Current.Resources.Contains(key))
                            {
                                var drawing = Application.Current.Resources[key] as DrawingImage;
                                if (drawing != null)
                                {
                                    img = new Image { Source = drawing, Width = 14, Height = 14, Margin = new Thickness(0, 0, 6, 0) };
                                    panel.Children.Add(img);
                                }
                            }
                        }
                    }
                    catch { }

                    panel.Children.Add(new TextBlock { Text = a.Label, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center });

                    btn.Content = panel;
                    btn.Tag = a.Id;
                    btn.Click += (s, e) => ActionClicked?.Invoke(this, (string?)btn.Tag);

                    ActionsPanel.Children.Add(btn);
                }
            }

            Loaded += ToastWindow_Loaded;
        }

        private async void ToastWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // slide + fade in
            var fadeIn = new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(300)));
            var slideIn = new DoubleAnimation(20, 0, new Duration(TimeSpan.FromMilliseconds(300))) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            RootBorder.BeginAnimation(UIElement.OpacityProperty, fadeIn);
            (RootBorder.RenderTransform as TranslateTransform)?.BeginAnimation(TranslateTransform.XProperty, slideIn);

            try
            {
                await Task.Delay(_duration);
                Dismissed?.Invoke(this, EventArgs.Empty);
            }
            catch { }

            // slide + fade out
            var fadeOut = new DoubleAnimation(1, 0, new Duration(TimeSpan.FromMilliseconds(300)));
            var slideOut = new DoubleAnimation(0, 20, new Duration(TimeSpan.FromMilliseconds(300))) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
            fadeOut.Completed += (_, _) => Close();
            RootBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            (RootBorder.RenderTransform as TranslateTransform)?.BeginAnimation(TranslateTransform.XProperty, slideOut);
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
