using System;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ShowroomDualScreenPlayer
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var icon = new BitmapImage(
                new Uri("pack://application:,,,/Images/App.png", UriKind.RelativeOrAbsolute)
            );

            // Nếu ControllerWindow là StartupUri thì khi MainWindow tạo xong,
            // bạn có thể set như sau:
            this.Activated += (_, __) =>
            {
                if (this.MainWindow != null)
                    this.MainWindow.Icon = icon;
            };

            var splash = new SplashScreen("Images/IntroLogo.png");
            splash.Show(false); // hiển thị và tự mình đóng sau

            var main = new Windows.ControllerWindow();
            MainWindow = main;

            main.Loaded += (_, __) =>
            {
                // đóng splash mượt sau khi main load xong
                splash.Close(TimeSpan.FromMilliseconds(1000));
            };

            main.Show();
        }
    }
}
