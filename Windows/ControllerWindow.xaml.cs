// File: Windows/ControllerWindow.xaml.cs
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using ShowroomDualScreenPlayer.Animations;
using ShowroomDualScreenPlayer.Models;

namespace ShowroomDualScreenPlayer.Windows
{
    public partial class ControllerWindow : Window
    {
        private ObservableCollection<VideoItem> _allVideos;
        private ObservableCollection<VideoItem> _filteredVideos;
        private List<string> _categories;
        private PlayerWindow? _playerWindow;
        private int _currentIndex = -1;
        private string _currentCategory = "All";
        private bool _sidebarVisible = true;

        public ControllerWindow()
        {
            InitializeComponent();
            _allVideos = new ObservableCollection<VideoItem>();
            _filteredVideos = new ObservableCollection<VideoItem>();
            _categories = new List<string>();
            VideoListBox.ItemsSource = _filteredVideos;
            LoadVideosFromSubfolders();
            UpdateControlsState();
        }

        private void HamburgerButton_Click(object sender, RoutedEventArgs e)
        {
            _sidebarVisible = !_sidebarVisible;

            var animation = new GridLengthAnimation
            {
                From = new GridLength(SidebarColumn.Width.Value, GridUnitType.Pixel),
                Duration = TimeSpan.FromMilliseconds(250),
                To = _sidebarVisible ? new GridLength(280, GridUnitType.Pixel) : new GridLength(60, GridUnitType.Pixel),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };

            if (_sidebarVisible)
            {
                // Make content visible before expanding so it appears as the sidebar grows
                CategoriesTitle.Visibility = Visibility.Visible;
                CategoriesPanel.Visibility = Visibility.Visible;
                LogoPanel.Visibility = Visibility.Visible;
            }

            var sb = new Storyboard();
            Storyboard.SetTarget(animation, SidebarColumn);
            Storyboard.SetTargetProperty(animation, new PropertyPath("Width"));
            sb.Children.Add(animation);

            if (!_sidebarVisible)
            {
                // Defer collapsing inner content until the animation completes so the collapse is smooth
                sb.Completed += (s, ev) =>
                {
                    CategoriesTitle.Visibility = Visibility.Collapsed;
                    CategoriesPanel.Visibility = Visibility.Collapsed;
                    LogoPanel.Visibility = Visibility.Collapsed;
                };
            }

            sb.Begin(this, true);
        }

        private void LoadVideosFromSubfolders()
        {
            try
            {
                string exePath = AppDomain.CurrentDomain.BaseDirectory;
                string videosFolder = Path.Combine(exePath, "Videos");

                if (!Directory.Exists(videosFolder))
                {
                    Directory.CreateDirectory(videosFolder);
                    MessageBox.Show($"Videos folder created at: {videosFolder}\n\n" +
                                    "STRUCTURE:\n" +
                                    "Videos/\n" +
                                    "  ├─ Category1/\n" +
                                    "  │   ├─ video1.mp4\n" +
                                    "  │   ├─ video1.jpg (thumbnail)\n" +
                                    "  │   └─ video2.mp4\n" +
                                    "  └─ Category2/\n" +
                                    "      └─ video3.mp4\n\n" +
                                    "Supported formats: .mp4, .wmv, .avi\n" +
                                    "Thumbnail formats: .jpg, .jpeg, .png, .bmp",
                                    "Videos Folder Created",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Information);
                    return;
                }

                _allVideos.Clear();
                _categories.Clear();
                _categories.Add("All");

                var subfolders = Directory.GetDirectories(videosFolder);

                foreach (var subfolder in subfolders.OrderBy(f => f))
                {
                    string categoryName = Path.GetFileName(subfolder);
                    _categories.Add(categoryName);

                    string[] extensions = { "*.mp4", "*.wmv", "*.avi" };
                    var videoFiles = extensions
                        .SelectMany(ext => Directory.GetFiles(subfolder, ext, SearchOption.TopDirectoryOnly))
                        .OrderBy(f => f)
                        .ToList();

                    foreach (var file in videoFiles)
                    {
                        var videoItem = new VideoItem
                        {
                            Title = Path.GetFileNameWithoutExtension(file),
                            Path = file,
                            Category = categoryName
                        };
                        videoItem.LoadThumbnail();
                        _allVideos.Add(videoItem);
                    }
                }

                CreateCategoryButtons();
                FilterByCategory("All");

                if (_allVideos.Count == 0)
                {
                    MessageBox.Show($"No video files found in: {videosFolder}\n\n" +
                                    "Please create subfolders as categories and add videos.\n" +
                                    "Example: Videos/AirConditioner/video1.mp4",
                                    "No Videos Found",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading videos: {ex.Message}",
                                "Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
            }
        }

        private void CreateCategoryButtons()
        {
            CategoriesPanel.Children.Clear();

            foreach (var category in _categories)
            {
                var button = new Button
                {
                    Content = category,
                    Tag = category
                };

                if (category == "All")
                {
                    button.Style = (Style)FindResource("SelectedCategoryButtonStyle");
                }
                else
                {
                    button.Style = (Style)FindResource("CategoryButtonStyle");
                }

                button.Click += CategoryButton_Click;
                CategoriesPanel.Children.Add(button);
            }
        }

        private void CategoryButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string category)
            {
                foreach (Button btn in CategoriesPanel.Children)
                {
                    btn.Style = (Style)FindResource("CategoryButtonStyle");
                }

                button.Style = (Style)FindResource("SelectedCategoryButtonStyle");
                FilterByCategory(category);
            }
        }

        private void FilterByCategory(string category)
        {
            _currentCategory = category;
            _filteredVideos.Clear();

            var videosToShow = category == "All"
                ? _allVideos
                : _allVideos.Where(v => v.Category == category);

            foreach (var video in videosToShow)
            {
                _filteredVideos.Add(video);
            }
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            PlaySelectedVideo();
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            StopPlayback();
        }

        private void PreviousButton_Click(object sender, RoutedEventArgs e)
        {
            PlayPrevious();
        }

        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            PlayNext();
        }

        private void VideoListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            PlaySelectedVideo();
        }

        private void VideoListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateControlsState();
        }

        private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_playerWindow != null)
            {
                _playerWindow.SetVolume(VolumeSlider.Value);
            }
        }

        private void PlaySelectedVideo()
        {
            if (VideoListBox.SelectedItem is VideoItem selectedVideo)
            {
                _currentIndex = VideoListBox.SelectedIndex;
                PlayVideo(selectedVideo);
            }
            else if (_filteredVideos.Count > 0)
            {
                _currentIndex = 0;
                VideoListBox.SelectedIndex = 0;
                PlayVideo(_filteredVideos[0]);
            }
        }

        private void PlayVideo(VideoItem video)
        {
            try
            {
                if (_playerWindow == null || !_playerWindow.IsLoaded)
                {
                    _playerWindow = new PlayerWindow();
                    _playerWindow.Closed += PlayerWindow_Closed;
                }

                bool loop = LoopCheckBox.IsChecked ?? true;
                _playerWindow.Play(video, loop);
                _playerWindow.SetVolume(VolumeSlider.Value);
                _playerWindow.Show();

                NowPlayingLabel.Text = $"Now Playing: {video.Title}";
                UpdateControlsState();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error playing video: {ex.Message}",
                                "Playback Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
            }
        }

        private void PlayerWindow_Closed(object? sender, EventArgs e)
        {
            _playerWindow = null;
            NowPlayingLabel.Text = "No video playing";
        }

        private void StopPlayback()
        {
            if (_playerWindow != null)
            {
                _playerWindow.StopPlayback();
                _playerWindow.Close();
                _playerWindow = null;
            }
            NowPlayingLabel.Text = "No video playing";
        }

        private void PlayNext()
        {
            if (_filteredVideos.Count == 0) return;

            _currentIndex++;
            if (_currentIndex >= _filteredVideos.Count)
            {
                _currentIndex = 0;
            }

            VideoListBox.SelectedIndex = _currentIndex;
            PlayVideo(_filteredVideos[_currentIndex]);
        }

        private void PlayPrevious()
        {
            if (_filteredVideos.Count == 0) return;

            _currentIndex--;
            if (_currentIndex < 0)
            {
                _currentIndex = _filteredVideos.Count - 1;
            }

            VideoListBox.SelectedIndex = _currentIndex;
            PlayVideo(_filteredVideos[_currentIndex]);
        }

        private void UpdateControlsState()
        {
            bool hasVideos = _filteredVideos.Count > 0;

            PlayButton.IsEnabled = hasVideos;
            StopButton.IsEnabled = _playerWindow != null && _playerWindow.IsLoaded;
            NextButton.IsEnabled = hasVideos && _filteredVideos.Count > 1;
            PreviousButton.IsEnabled = hasVideos && _filteredVideos.Count > 1;
        }

        protected override void OnClosed(EventArgs e)
        {
            StopPlayback();
            base.OnClosed(e);
        }
    }
}