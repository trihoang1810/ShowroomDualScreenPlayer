// File: Windows/PlayerWindow.xaml.cs
using System;
using System.Linq;
using System.Windows;
using ShowroomDualScreenPlayer.Models;

namespace ShowroomDualScreenPlayer.Windows
{
    public partial class PlayerWindow : Window
    {
        private bool _loopEnabled;
        private VideoItem? _currentVideo;

        public PlayerWindow()
        {
            InitializeComponent();
            PositionOnSecondaryScreen();
        }

        private void PositionOnSecondaryScreen()
        {
            try
            {
                var screens = System.Windows.Forms.Screen.AllScreens;

                if (screens.Length > 1)
                {
                    var secondaryScreen = screens.FirstOrDefault(s => !s.Primary) ?? screens[1];
                    
                    this.Left = secondaryScreen.WorkingArea.Left;
                    this.Top = secondaryScreen.WorkingArea.Top;
                    this.Width = secondaryScreen.WorkingArea.Width;
                    this.Height = secondaryScreen.WorkingArea.Height;
                }
                else
                {
                    var primaryScreen = screens[0];
                    this.Left = primaryScreen.WorkingArea.Left;
                    this.Top = primaryScreen.WorkingArea.Top;
                    this.Width = primaryScreen.WorkingArea.Width;
                    this.Height = primaryScreen.WorkingArea.Height;
                }
            }
            catch
            {
                this.WindowState = WindowState.Maximized;
            }
        }

        public void Play(VideoItem item, bool loop = true)
        {
            try
            {
                _currentVideo = item;
                _loopEnabled = loop;

                MediaPlayer.Source = new Uri(item.Path, UriKind.Absolute);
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
            catch
            {
            }
        }

        public void SetVolume(double volume01)
        {
            try
            {
                MediaPlayer.Volume = Math.Clamp(volume01, 0.0, 1.0);
            }
            catch
            {
            }
        }

        private void MediaPlayer_MediaEnded(object sender, RoutedEventArgs e)
        {
            if (_loopEnabled && _currentVideo != null)
            {
                MediaPlayer.Position = TimeSpan.Zero;
                MediaPlayer.Play();
            }
            else
            {
                StopPlayback();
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
    }
}
