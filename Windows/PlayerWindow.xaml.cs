using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using ShowroomDualScreenPlayer.Models;

namespace ShowroomDualScreenPlayer.Windows
{
    public partial class PlayerWindow : Window
    {
        private bool _loopEnabled;
        private VideoItem? _currentVideo;

        // NEW: event báo cho controller biết là video đã kết thúc
        public event EventHandler? PlaybackEnded;
        private readonly bool _debugUi;

        public PlayerWindow(bool debugUi = false)
        {
            InitializeComponent();

            _debugUi = debugUi || System.Diagnostics.Debugger.IsAttached;

            ApplyWindowMode();
            PositionOnSecondaryScreen();
        }
        public void SetLoop(bool enabled)
        {
            _loopEnabled = enabled;
        }
        private void ApplyWindowMode()
        {
            if (_debugUi)
            {
                Title = "Player (Debug)";
                WindowStyle = WindowStyle.SingleBorderWindow;
                ResizeMode = ResizeMode.CanResize;
                Topmost = false;
                ShowInTaskbar = true;
                WindowState = WindowState.Normal;

                Width = 900;
                Height = 600;
                Background = Brushes.White;
            }
            else
            {
                Title = "Player";
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                Topmost = true;
                ShowInTaskbar = false;
                Background = Brushes.White;
            }
        }

        // Made public so controller can force reposition before Show()
        public void PositionOnSecondaryScreen()
        {
            try
            {
                var screens = System.Windows.Forms.Screen.AllScreens;

                WindowStartupLocation = WindowStartupLocation.Manual;

                // Khi debug thì không ép Maximize
                if (_debugUi)
                {
                    var target = screens.Length > 1
                        ? (screens.FirstOrDefault(s => !s.Primary) ?? screens[1])
                        : screens[0];

                    Left = target.WorkingArea.Left + 50;
                    Top = target.WorkingArea.Top + 50;
                    return;
                }

                // Chế độ showroom
                WindowState = WindowState.Normal;

                if (screens.Length > 1)
                {
                    var secondaryScreen = screens.FirstOrDefault(s => !s.Primary) ?? screens[1];

                    Left = secondaryScreen.WorkingArea.Left;
                    Top = secondaryScreen.WorkingArea.Top;
                    Width = secondaryScreen.WorkingArea.Width;
                    Height = secondaryScreen.WorkingArea.Height;
                }
                else
                {
                    var primaryScreen = screens[0];
                    Left = primaryScreen.WorkingArea.Left;
                    Top = primaryScreen.WorkingArea.Top;
                    Width = primaryScreen.WorkingArea.Width;
                    Height = primaryScreen.WorkingArea.Height;
                }

                WindowState = WindowState.Maximized;
            }
            catch
            {
                if (!_debugUi)
                    WindowState = WindowState.Maximized;
            }
        }

        public void Play(VideoItem item, bool loop = true)
        {
            try
            {
                _currentVideo = item;
                _loopEnabled = loop;

                MediaPlayer.Source = new Uri(item.Path, UriKind.Absolute);
                MediaPlayer.Position = TimeSpan.Zero;
                MediaPlayer.Play();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error playing video: {ex.Message}",
                                "Playback Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
            }
        }

        public void StopPlayback()
        {
            try
            {
                MediaPlayer.Stop();
                MediaPlayer.Source = null;
                _currentVideo = null;
            }
            catch { }
        }

        public void SetVolume(double volume01)
        {
            try
            {
                MediaPlayer.Volume = Math.Clamp(volume01, 0.0, 1.0);
            }
            catch { }
        }

        private void MediaPlayer_MediaEnded(object sender, RoutedEventArgs e)
        {
            if (_loopEnabled && _currentVideo != null)
            {
                // Loop cùng một video
                MediaPlayer.Position = TimeSpan.Zero;
                MediaPlayer.Play();
            }
            else
            {
                // Dừng video hiện tại, sau đó báo cho ControllerWindow
                StopPlayback();
                PlaybackEnded?.Invoke(this, EventArgs.Empty);
            }
        }

        private void MediaPlayer_MediaFailed(object sender, ExceptionRoutedEventArgs e)
        {
            MessageBox.Show($"Media playback failed: {e.ErrorException?.Message}",
                            "Media Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
            StopPlayback();
        }

        protected override void OnClosed(EventArgs e)
        {
            StopPlayback();
            base.OnClosed(e);
        }

        //internal object PausePlayback()
        //{
        //    throw new NotImplementedException();
        //}

        public void PausePlayback()
{
    try
    {
        if (MediaPlayer.Source != null)
        {
            MediaPlayer.Pause();
        }
    }
    catch
    {
        // Bạn có thể log nếu muốn
    }
}

        public void ResumePlayback()
        {
            try
            {
                if (MediaPlayer.Source != null)
                {
                    MediaPlayer.Play();
                }
            }
            catch
            {
            }
        }
        public TimeSpan GetPosition()
        {
            try
            {
                return MediaPlayer.Position;
            }
            catch
            {
                return TimeSpan.Zero;
            }
        }

        public TimeSpan? GetNaturalDuration()
        {
            try
            {
                if (MediaPlayer.NaturalDuration.HasTimeSpan)
                    return MediaPlayer.NaturalDuration.TimeSpan;
            }
            catch { }

            return null;
        }

        public void Seek(TimeSpan position)
        {
            try
            {
                if (MediaPlayer.Source == null) return;

                // clamp an toàn nếu đã có duration
                var dur = GetNaturalDuration();
                if (dur != null)
                {
                    if (position < TimeSpan.Zero) position = TimeSpan.Zero;
                    if (position > dur.Value) position = dur.Value;
                }

                MediaPlayer.Position = position;
            }
            catch
            {
            }
        }

        private void MediaPlayer_MediaOpened(object sender, RoutedEventArgs e)
        {
            // Không bắt buộc làm gì ở đây, để event tồn tại cho ổn định workflow
        }
    }
}
