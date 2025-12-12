// File: Windows/ControllerWindow.xaml.cs
using ShowroomDualScreenPlayer.Animations;
using ShowroomDualScreenPlayer.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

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
        private readonly DispatcherTimer _positionTimer;
        private bool _isUserScrubbing;
        // Realtime search query
        private string _searchQuery = string.Empty;

        // Drag-to-scroll support fields
        private bool _isScrollDragging = false;
        private Point _scrollDragStart;
        private double _scrollStartOffset;

        private const double DragThreshold = 4.0; // pixels

        // Touch drag-to-scroll
        private bool _isTouchDragging = false;
        private TouchDevice? _activeTouch;
        private Point _touchStartPoint;
        private double _touchStartOffset;

        // CATEGORY: drag-to-scroll bằng chuột
        private bool _isCategoryScrollDragging = false;
        private bool _isCategoryPotentialDrag = false;
        private Point _categoryMouseDownPoint;
        private Point _categoryScrollDragStart;
        private double _categoryScrollStartOffset;


        // CATEGORY: drag-to-scroll bằng touch
        private bool _isCategoryTouchDragging = false;
        private TouchDevice? _activeCategoryTouch;
        private Point _categoryTouchStartPoint;
        private double _categoryTouchStartOffset;

        // Bật/tắt hiển thị tên tiếng Việt
        private bool _useVietnameseTitles = false;

        // Bảng dịch ENG -> VIE đọc từ TextList.csv
        private readonly Dictionary<string, string> _titleTranslations =
        new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase);


        // Deterministic emoji/icon palette for category representation
        private static readonly string[] CategoryIcons = new[]
        {
            "🎬","📁","📺","🎵","🔧","🛠️","🏷️","🌟","🌈","🌀",
            "🛰️","🧭","🔔","📷","🎯","🔋","💡","🧩","🗂️","✇","❆","❁"
        };

        public ControllerWindow()
        {
            InitializeComponent();
            _positionTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(250)
            };
            _positionTimer.Tick += PositionTimer_Tick;
            _positionTimer.Start();
            _allVideos = new ObservableCollection<VideoItem>();
            _filteredVideos = new ObservableCollection<VideoItem>();
            _categories = new List<string>();
            VideoListBox.ItemsSource = _filteredVideos;
            // Đọc file TextList/TextList.csv
            Debug.WriteLine("[Controller] Before LoadTitleTranslations");
            LoadTitleTranslations();
            Debug.WriteLine("[Controller] After LoadTitleTranslations");
            LoadVideosFromSubfolders();
            UpdateControlsState();
            UpdateLanguageToggleVisual();
            Debug.WriteLine("[Controller] Constructor end");
            // KIỂM TRA MÀN HÌNH THỨ 2 NGAY KHI KHỞI ĐỘNG
            if (!CheckSecondScreen())
            {
                // Nếu không có màn hình thứ 2, hiện cảnh báo và tắt app
                MessageBox.Show(
                   "⚠️ SECOND DISPLAY NOT DETECTED!\n\n" +
                "This application requires 2 displays to operate:\n" +
                "• Display 1: Controller (control)\n" +
                "• Display 2: Player (video playback)\n\n" +
                "Please:\n" +
                "1. Connect a second display\n" +
                "2. Make sure Windows detects the display\n" +
                "3. Restart the application\n\n" +
                "The application will close automatically.",
                "Second display required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                // Đóng app
                if (!System.Diagnostics.Debugger.IsAttached)
                {
                    Application.Current.Shutdown();
                }
                return;
            }


            // Tự động play video đầu tiên nếu có video
            AutoPlayFirstVideo();
            //_allVideos = new ObservableCollection<VideoItem>();
            //_filteredVideos = new ObservableCollection<VideoItem>();
            //_categories = new List<string>();
            //VideoListBox.ItemsSource = _filteredVideos;

        }

        private bool CheckSecondScreen()
        {
            try
            {
                var screens = System.Windows.Forms.Screen.AllScreens;

                // Log thông tin màn hình để debug
                System.Diagnostics.Debug.WriteLine($"=== SCREEN DETECTION ===");
                System.Diagnostics.Debug.WriteLine($"Total screens detected: {screens.Length}");

                for (int i = 0; i < screens.Length; i++)
                {
                    var screen = screens[i];
                    System.Diagnostics.Debug.WriteLine($"Screen {i + 1}:");
                    System.Diagnostics.Debug.WriteLine($"  Device: {screen.DeviceName}");
                    System.Diagnostics.Debug.WriteLine($"  Primary: {screen.Primary}");
                    System.Diagnostics.Debug.WriteLine($"  Bounds: {screen.Bounds}");
                    System.Diagnostics.Debug.WriteLine($"  Working Area: {screen.WorkingArea}");
                }

                // Kiểm tra có ít nhất 2 màn hình
                if (screens.Length < 2)
                {
                    System.Diagnostics.Debug.WriteLine("❌ KHÔNG ĐỦ MÀN HÌNH! Chỉ phát hiện " + screens.Length + " màn hình.");
                    return false;
                }

                System.Diagnostics.Debug.WriteLine("✅ Phát hiện đủ màn hình!");
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Lỗi kiểm tra màn hình: {ex.Message}");
                return false;
            }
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
                                    "  +- Category1/\n" +
                                    "  ¦   +- video1.mp4\n" +
                                    "  ¦   +- video1.jpg (thumbnail)\n" +
                                    "  ¦   +- video2.mp4\n" +
                                    "  +- Category2/\n" +
                                    "      +- video3.mp4\n\n" +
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
                        string englishTitle = Path.GetFileNameWithoutExtension(file);

                        var videoItem = new VideoItem
                        {
                            Path = file,
                            Category = categoryName,
                            EnglishTitle = englishTitle,   // lưu lại bản gốc EN
                            Title = englishTitle,   // lúc khởi động hiển thị EN
                            VietnameseTitle = string.Empty   // sẽ gán bên dưới nếu có
                        };

                        // Map sang dictionary CSV
                        string key = NormalizeTitleKey(englishTitle);

                        string viTitle;
                        bool hasTrans = _titleTranslations.TryGetValue(key, out viTitle);
                        if (hasTrans)
                        {
                            videoItem.VietnameseTitle = viTitle;
                        }

                        Debug.WriteLine($"[VideoLoad] File='{file}' | EN='{englishTitle}' | key='{key}' | hasTrans={hasTrans}");

                        videoItem.LoadThumbnail();
                        _allVideos.Add(videoItem);
                    }


                }
                ReorderCategories();
                
                CreateCategoryButtons();
                // Apply default filters after loading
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
                    Tag = category,
                    Padding = new Thickness(18, 12, 18, 12),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    MinWidth = 180,
                    Margin = new Thickness(8, 6, 8, 6)
                };

                // Build content: icon + category name (bigger)
                var contentGrid = new Grid
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };

                contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });


                var iconText = new TextBlock
                {
                    Text = GetIconForCategory(category),
                    FontSize = 22,
                    Margin = new Thickness(0, 0, 12, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(iconText, 0);
                var labelText = new TextBlock
                {
                    Text = category,
                    FontSize = 16,
                    VerticalAlignment = VerticalAlignment.Center,

                    TextWrapping = TextWrapping.Wrap,
                    TextTrimming = TextTrimming.None
                };
                Grid.SetColumn(labelText, 1);

                contentGrid.Children.Add(iconText);
                contentGrid.Children.Add(labelText);

                button.Content = contentGrid;

                if (category == "All")
                {
                    button.Style = (Style)FindResource("SelectedCategoryButtonStyle");
                }
                else
                {
                    button.Style = (Style)FindResource("CategoryButtonStyle");
                }

                // ép lại sau style để đảm bảo template nhận đúng
                button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                button.HorizontalAlignment = HorizontalAlignment.Stretch;


                button.Click += CategoryButton_Click;
                CategoriesPanel.Children.Add(button);
            }
        }

        // Deterministic selection of an icon from the palette based on category name.
        private static string GetIconForCategory(string category)
        {
            if (string.IsNullOrEmpty(category))
                return CategoryIcons[0];

            // Use SHA256 to produce a stable hash across runs and platforms
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(category));
            int idx = Math.Abs(BitConverter.ToInt32(bytes, 0)) % CategoryIcons.Length;
            return CategoryIcons[idx];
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

        private void RefreshCategoriesButton_Click(object sender, RoutedEventArgs e)
        {
            // Re-scan the Videos folder and rebuild category buttons + refresh UI state.
            LoadVideosFromSubfolders();
            UpdateControlsState();
        }

        private void FilterByCategory(string category)
        {
            // update current category and re-apply combined filters
            _currentCategory = category;
            ApplyFilters();
        }

        // Apply category + realtime search filters
        private void ApplyFilters()
        {
            _filteredVideos.Clear();

            IEnumerable<VideoItem> videos = _currentCategory == "All"
                ? _allVideos
                : _allVideos.Where(v => v.Category == _currentCategory);

            var query = (_searchQuery ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(query))
            {
                videos = videos.Where(v => !string.IsNullOrEmpty(v.Title) &&
                                           v.Title.IndexOf(query, StringComparison.InvariantCultureIgnoreCase) >= 0);
            }

            // Sort theo số đầu dòng trước, rồi mới tới Title để ổn định
            var ordered = videos
                .OrderBy(v => GetLeadingNumberFromVideo(v))   // hoặc GetLeadingNumber(v.Title)
                .ThenBy(v => v.Title, StringComparer.InvariantCultureIgnoreCase);

            foreach (var v in ordered)
            {
                _filteredVideos.Add(v);
            }


            UpdateControlsState();
        }
        private static int GetLeadingNumberFromVideo(VideoItem v)
        {
            // Ưu tiên EnglishTitle để ổn định
            var baseTitle = string.IsNullOrWhiteSpace(v.EnglishTitle) ? v.Title : v.EnglishTitle;
            return GetLeadingNumber(baseTitle);
        }


        // Realtime TextChanged handler (no Enter required)
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox tb)
            {
                _searchQuery = tb.Text;
                ApplyFilters();
            }
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            PlaySelectedVideo();
        }
        private void ResumeButton_Click(object sender, RoutedEventArgs e)
        {
            ResumePlayback();
        }

        private void ResumePlayback()
        {
            if (_playerWindow != null && _playerWindow.IsLoaded)
            {
                _playerWindow.ResumePlayback();
            }
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            PausePlayback();
        }

        private void PausePlayback()
        {
            if (_playerWindow != null && _playerWindow.IsLoaded)
            {
                _playerWindow.PausePlayback(); // không cần nhận giá trị trả về
            }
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

                    // NEW: đăng ký event báo hết video
                    _playerWindow.PlaybackEnded += PlayerWindow_PlaybackEnded;

                    _playerWindow.Show();
                }

                // Positioning should happen after the window is shown — dispatch at Loaded priority to ensure
                _playerWindow.Dispatcher.BeginInvoke((Action)(() =>
                {
                    try
                    {
                        _playerWindow.PositionOnSecondaryScreen();
                    }
                    catch
                    {
                        // ignore positioning failures (will still try to play)
                    }
                }), System.Windows.Threading.DispatcherPriority.Loaded);

                bool loop = LoopCheckBox.IsChecked ?? true;
                _playerWindow.Play(video, loop);
                _playerWindow.SetLoop(loop); // tùy, có thể bỏ vì Play đã set rồi nhưng giữ cho rõ ràng
                _playerWindow.SetVolume(VolumeSlider.Value);


                // Ensure the player is visible and in front on the target screen
                try { _playerWindow.Activate(); } catch { }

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
        private void LoopCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (_playerWindow != null && _playerWindow.IsLoaded)
            {
                bool loop = LoopCheckBox.IsChecked == true;
                _playerWindow.SetLoop(loop);
            }
        }
        private void PlayerWindow_PlaybackEnded(object? sender, EventArgs e)
        {
            // Chỉ xử lý auto-next ở đây
            Dispatcher.Invoke(() =>
            {
                AutoPlayNextSkippingInstructions();
            });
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
            bool isPlaying = _playerWindow != null && _playerWindow.IsLoaded;

            PlayButton.IsEnabled = hasVideos;
            StopButton.IsEnabled = _playerWindow != null && _playerWindow.IsLoaded;
            PauseButton.IsEnabled = isPlaying;
            NextButton.IsEnabled = hasVideos && _filteredVideos.Count > 1;
            PreviousButton.IsEnabled = hasVideos && _filteredVideos.Count > 1;
        }

        // Custom title bar handlers
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                // double-click toggles maximize
                WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
            }
            else
            {
                try { DragMove(); } catch { }
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void MaximizeRestoreButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

        // ScrollViewer drag-to-scroll handlers (updated to preserve focus on click)
        private void VideoScrollViewer_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Nếu click trúng vào một ListBoxItem (tile video) -> để ListBox xử lý chọn, KHÔNG drag
            var original = e.OriginalSource as DependencyObject;
            var container = ItemsControl.ContainerFromElement(VideoListBox, original) as ListBoxItem;
            if (container != null)
            {
                // Không set e.Handled, không capture -> click bình thường (chuột hoặc touch)
                return;
            }

            // Click vùng trống -> bắt đầu drag scroll
            _scrollDragStart = e.GetPosition(VideoScrollViewer);
            _scrollStartOffset = VideoScrollViewer.VerticalOffset;
            _isScrollDragging = true;
            VideoScrollViewer.CaptureMouse();
            e.Handled = true;
        }

        private void VideoScrollViewer_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isScrollDragging) return;

            var current = e.GetPosition(VideoScrollViewer);
            double deltaY = current.Y - _scrollDragStart.Y;
            double newOffset = _scrollStartOffset - deltaY;

            VideoScrollViewer.ScrollToVerticalOffset(newOffset);
            e.Handled = true;
        }

        private void VideoScrollViewer_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isScrollDragging) return;

            _isScrollDragging = false;
            VideoScrollViewer.ReleaseMouseCapture();
            e.Handled = true;
        }

        private void VideoScrollViewer_MouseLeave(object sender, MouseEventArgs e)
        {
            if (!_isScrollDragging) return;

            _isScrollDragging = false;
            VideoScrollViewer.ReleaseMouseCapture();
        }


        protected override void OnClosed(EventArgs e)
        {
            StopPlayback();
            base.OnClosed(e);
        }
        private void PositionTimer_Tick(object? sender, EventArgs e)
        {
            if (_playerWindow == null || !_playerWindow.IsLoaded)
            {
                SetProgressUnavailable();
                return;
            }

            var duration = _playerWindow.GetNaturalDuration();
            if (duration == null || duration.Value.TotalSeconds <= 0)
            {
                SetProgressUnavailable();
                return;
            }

            PositionSlider.IsEnabled = true;
            PositionSlider.Maximum = duration.Value.TotalSeconds;

            if (!_isUserScrubbing)
            {
                var pos = _playerWindow.GetPosition();
                var safeSec = Math.Max(0, Math.Min(pos.TotalSeconds, PositionSlider.Maximum));
                PositionSlider.Value = safeSec;

                PositionTimeText.Text = $"{FormatTime(pos)} / {FormatTime(duration.Value)}";
            }
        }

        private void SetProgressUnavailable()
        {
            PositionSlider.IsEnabled = false;
            PositionSlider.Minimum = 0;
            PositionSlider.Maximum = 1;
            PositionSlider.Value = 0;
            PositionTimeText.Text = "--:--/--:--";
        }

        private static string FormatTime(TimeSpan t)
        {
            if (t.TotalHours >= 1)
                return t.ToString(@"hh\:mm\:ss");
            return t.ToString(@"mm\:ss");
        }
        private void PositionSlider_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _isUserScrubbing = true;
        }

        private void PositionSlider_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            CommitSeekFromSlider();
            _isUserScrubbing = false;
        }

        private void PositionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUserScrubbing) return;

            if (_playerWindow == null || !_playerWindow.IsLoaded) return;

            var duration = _playerWindow.GetNaturalDuration();
            if (duration == null) return;

            var previewPos = TimeSpan.FromSeconds(PositionSlider.Value);
            PositionTimeText.Text = $"{FormatTime(previewPos)} / {FormatTime(duration.Value)}";
        }

        private void CommitSeekFromSlider()
        {
            if (_playerWindow == null || !_playerWindow.IsLoaded) return;

            var duration = _playerWindow.GetNaturalDuration();
            if (duration == null) return;

            var newPos = TimeSpan.FromSeconds(PositionSlider.Value);
            _playerWindow.Seek(newPos);

            // cập nhật label ngay để tránh cảm giác trễ
            PositionTimeText.Text = $"{FormatTime(newPos)} / {FormatTime(duration.Value)}";
        }
        private void VideoScrollViewer_TouchDown(object sender, TouchEventArgs e)
        {
            _activeTouch = e.TouchDevice;
            _touchStartPoint = e.GetTouchPoint(VideoScrollViewer).Position;
            _touchStartOffset = VideoScrollViewer.VerticalOffset;
            _isTouchDragging = false;
        }

        private void VideoScrollViewer_TouchMove(object sender, TouchEventArgs e)
        {
            if (_activeTouch == null || e.TouchDevice != _activeTouch)
                return;

            var currentPoint = e.GetTouchPoint(VideoScrollViewer).Position;
            var deltaY = currentPoint.Y - _touchStartPoint.Y;

            // Nếu chưa đủ xa thì coi như tap, không cuộn
            if (!_isTouchDragging)
            {
                if (Math.Abs(deltaY) < DragThreshold)
                    return;

                _isTouchDragging = true;
            }

            var newOffset = _touchStartOffset - deltaY;
            VideoScrollViewer.ScrollToVerticalOffset(newOffset);
            e.Handled = true;   // đánh dấu là đã xử lý cuộn bằng touch
        }

        private void VideoScrollViewer_TouchUp(object sender, TouchEventArgs e)
        {
            if (_activeTouch != null && e.TouchDevice == _activeTouch)
            {
                if (_isTouchDragging)
                {
                    // kết thúc một lần kéo – đã cuộn rồi nên mark handled
                    e.Handled = true;
                }

                _activeTouch = null;
                _isTouchDragging = false;
            }
        }
        private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T t) return t;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        private void CategoryScrollViewer_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var original = e.OriginalSource as DependencyObject;
            // Nếu click trúng Button category -> để Button xử lý Click, không drag
            var button = FindAncestor<Button>(original);
            if (button != null)
            {
                // Cho phép bình thường: tap = chọn category
                return;
            }

            // Click vùng trống -> bắt đầu drag scroll
            _categoryScrollDragStart = e.GetPosition(CategoryScrollViewer);
            _categoryScrollStartOffset = CategoryScrollViewer.VerticalOffset;
            _isCategoryScrollDragging = true;
            CategoryScrollViewer.CaptureMouse();
            e.Handled = true;
        }

        private void CategoryScrollViewer_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isCategoryScrollDragging) return;

            var current = e.GetPosition(CategoryScrollViewer);
            double deltaY = current.Y - _categoryScrollDragStart.Y;
            double newOffset = _categoryScrollStartOffset - deltaY;

            CategoryScrollViewer.ScrollToVerticalOffset(newOffset);
            e.Handled = true;
        }

        private void CategoryScrollViewer_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isCategoryScrollDragging) return;

            _isCategoryScrollDragging = false;
            CategoryScrollViewer.ReleaseMouseCapture();
            e.Handled = true;
        }

        private void CategoryScrollViewer_MouseLeave(object sender, MouseEventArgs e)
        {
            if (!_isCategoryScrollDragging) return;

            _isCategoryScrollDragging = false;
            CategoryScrollViewer.ReleaseMouseCapture();
        }


        private void CategoryScrollViewer_TouchDown(object sender, TouchEventArgs e)
        {
            _activeCategoryTouch = e.TouchDevice;
            _categoryTouchStartPoint = e.GetTouchPoint(CategoryScrollViewer).Position;
            _categoryTouchStartOffset = CategoryScrollViewer.VerticalOffset;
            _isCategoryTouchDragging = false;
        }

        private void CategoryScrollViewer_TouchMove(object sender, TouchEventArgs e)
        {
            if (_activeCategoryTouch == null || e.TouchDevice != _activeCategoryTouch)
                return;

            var currentPoint = e.GetTouchPoint(CategoryScrollViewer).Position;
            var deltaY = currentPoint.Y - _categoryTouchStartPoint.Y;

            // Chưa kéo đủ xa: coi là tap -> để Button xử lý click
            if (!_isCategoryTouchDragging)
            {
                if (Math.Abs(deltaY) < DragThreshold)
                    return;

                _isCategoryTouchDragging = true;
            }

            var newOffset = _categoryTouchStartOffset - deltaY;
            CategoryScrollViewer.ScrollToVerticalOffset(newOffset);
            e.Handled = true;  // đã cuộn => không click nút nữa
        }

        private void CategoryScrollViewer_TouchUp(object sender, TouchEventArgs e)
        {
            if (_activeCategoryTouch != null && e.TouchDevice == _activeCategoryTouch)
            {
                if (_isCategoryTouchDragging)
                {
                    // kết thúc một lần kéo
                    e.Handled = true;
                }

                _activeCategoryTouch = null;
                _isCategoryTouchDragging = false;
            }
        }
        private void AutoPlayFirstVideo()
        {
            if (_filteredVideos == null || _filteredVideos.Count == 0)
                return;

            // Chọn phần tử đầu tiên trong danh sách đang được filter
            _currentIndex = 0;
            VideoListBox.SelectedIndex = 0;

            var firstVideo = _filteredVideos[0];
            PlayVideo(firstVideo);   // dùng lại hàm PlayVideo bạn đã có
        }
        private static string NormalizeTitleKey(string? title)
        {
            if (string.IsNullOrWhiteSpace(title))
                return string.Empty;

            title = title.Trim();

            var sb = new StringBuilder();
            foreach (char c in title)
            {
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(char.ToLowerInvariant(c));
                }
            }
            return sb.ToString();
        }



        private void LoadTitleTranslations()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string textListFolder = Path.Combine(baseDir, "TextList");
                string csvPath = Path.Combine(textListFolder, "TextList.csv");

                Debug.WriteLine($"[TextList] Looking for: {csvPath}");
                if (!File.Exists(csvPath))
                {
                    Debug.WriteLine("[TextList] File not found.");
                    return;
                }

                var lines = File.ReadAllLines(csvPath, Encoding.UTF8);
                Debug.WriteLine($"[TextList] Total lines (including header): {lines.Length}");
                if (lines.Length <= 1)
                {
                    Debug.WriteLine("[TextList] No data lines.");
                    return;
                }

                var headerParts = lines[0].Split(',');
                int engIndex = Array.FindIndex(headerParts,
                    h => string.Equals(h.Trim(), "ENG", StringComparison.InvariantCultureIgnoreCase));
                int vieIndex = Array.FindIndex(headerParts,
                    h => string.Equals(h.Trim(), "VIE", StringComparison.InvariantCultureIgnoreCase));

                Debug.WriteLine($"[TextList] ENG index: {engIndex}, VIE index: {vieIndex}");
                if (engIndex < 0 || vieIndex < 0)
                {
                    Debug.WriteLine("[TextList] Cannot find ENG/VIE columns in header.");
                    return;
                }

                for (int i = 1; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var cols = line.Split(',');
                    if (cols.Length <= Math.Max(engIndex, vieIndex))
                        continue;

                    var eng = cols[engIndex].Trim();
                    var vie = cols[vieIndex].Trim();
                    if (string.IsNullOrWhiteSpace(eng) || string.IsNullOrWhiteSpace(vie))
                        continue;

                    var key = NormalizeTitleKey(eng);
                    _titleTranslations[key] = vie;
                }

                Debug.WriteLine($"[TextList] Loaded translations: {_titleTranslations.Count}");
                foreach (var kv in _titleTranslations.Take(5))
                {
                    Debug.WriteLine($"[TextList] {kv.Key}  =>  {kv.Value}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadTitleTranslations error: {ex.Message}");
            }
        }

        private void ApplyLanguageToVideoTitles()
        {
            Debug.WriteLine($"[LangToggle] Use VI = {_useVietnameseTitles}");

            // Làm trên _allVideos, vì _filteredVideos cũng chỉ là view lên cùng object
            foreach (var v in _allVideos)
            {
                string vi = _useVietnameseTitles ? v.VietnameseTitle : string.Empty;

                string newTitle = string.IsNullOrWhiteSpace(vi)
                    ? v.EnglishTitle
                    : vi;

                Debug.WriteLine(
                    $"[ApplyLang] EN='{v.EnglishTitle}' | VI='{vi}' | NewTitle='{newTitle}'");

                v.Title = newTitle;   // property có INotifyPropertyChanged -> UI tự update
            }

            // Refresh lại view (nếu hàm này m đang dùng)
            ApplyFilters();
        }

        private void UpdateLanguageToggleVisual()
        {
            if (LanguageToggleButton == null)
                return;

            if (_useVietnameseTitles)
            {
                LanguageToggleButton.Content = "VI";
                LanguageToggleButton.Background = (Brush)FindResource("AccentBrush");
                LanguageToggleButton.Foreground = Brushes.White;
            }
            else
            {
                LanguageToggleButton.Content = "EN";
                LanguageToggleButton.Background = Brushes.Transparent;
                LanguageToggleButton.Foreground = Brushes.White;
            }
        }
        private void LanguageToggleButton_Click(object sender, RoutedEventArgs e)
        {
            _useVietnameseTitles = !_useVietnameseTitles;
            Debug.WriteLine($"[LangToggle] Use VI = {_useVietnameseTitles}");
            ApplyLanguageToVideoTitles();
            UpdateLanguageToggleVisual();
        }
        private bool IsInstructionGuide(VideoItem? item)
        {
            if (item == null) return false;

            // 1) Ưu tiên check theo Category (m đang set Category = tên folder)
            if (!string.IsNullOrEmpty(item.Category) &&
                item.Category.Equals("Instructions Guide", StringComparison.OrdinalIgnoreCase))
                return true;

            // 2) Phòng hờ nếu Category thay đổi, check luôn tên thư mục trong Path
            if (!string.IsNullOrEmpty(item.Path))
            {
                var dir = System.IO.Path.GetDirectoryName(item.Path) ?? string.Empty;
                if (dir.IndexOf("Instructions Guide", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }
        private int FindNextNonInstructionIndex(int currentIndex)
        {
            int count = VideoListBox.Items.Count;
            if (count == 0)
                return -1;

            // Bắt đầu từ video kế tiếp
            int index = (currentIndex + 1 + count) % count;

            // Scan tối đa 1 vòng playlist
            for (int i = 0; i < count; i++)
            {
                var item = VideoListBox.Items[index] as VideoItem;
                if (item != null && !IsInstructionGuide(item))
                    return index;

                index = (index + 1) % count;
            }

            // Không có video nào khác ngoài Instructions Guide
            return -1;
        }

        private void AutoPlayNextSkippingInstructions()
        {
            if (_filteredVideos == null || _filteredVideos.Count == 0)
            {
                NowPlayingLabel.Text = "No video playing";
                return;
            }

            // Lấy index hiện tại từ ListBox (ưu tiên) hoặc dùng _currentIndex
            int currentIndex = VideoListBox.SelectedIndex;
            if (currentIndex < 0 || currentIndex >= _filteredVideos.Count)
            {
                currentIndex = (_currentIndex >= 0 && _currentIndex < _filteredVideos.Count)
                    ? _currentIndex
                    : 0;
            }

            // Tìm video tiếp theo không thuộc "Instructions Guide"
            int nextIndex = FindNextNonInstructionIndex(currentIndex);

            if (nextIndex < 0)
            {
                // Không tìm được video nào khác ngoài Instructions Guide
                // => quay lại video ĐẦU TIÊN trong danh sách đang filter
                nextIndex = 0;
            }

            _currentIndex = nextIndex;
            VideoListBox.SelectedIndex = nextIndex;

            var nextVideo = _filteredVideos[nextIndex];
            PlayVideo(nextVideo);
        }
        /// <summary>
        /// Lấy số thứ tự ở đầu chuỗi Title, ví dụ:
        /// "1. Magnitude ..." -> 1
        /// "10. ABC" -> 10
        /// "  3   - XYZ" -> 3
        /// Nếu không có số đầu dòng thì trả về int.MaxValue (để sort xuống cuối).
        /// </summary>
        private static int GetLeadingNumber(string? title)
        {
            if (string.IsNullOrWhiteSpace(title))
                return int.MaxValue;

            title = title.Trim();

            int i = 0;

            // Bỏ khoảng trắng đầu
            while (i < title.Length && char.IsWhiteSpace(title[i]))
                i++;

            int start = i;

            // Lấy block số liên tục đầu tiên
            while (i < title.Length && char.IsDigit(title[i]))
                i++;

            // Không có chữ số nào ở đầu
            if (i == start)
                return int.MaxValue;

            var numberPart = title.Substring(start, i - start);

            // Thử parse, nếu quá lớn hoặc lỗi thì coi như không có số
            if (int.TryParse(numberPart, out int n))
                return n;

            return int.MaxValue;
        }
        private void ReorderCategories()
        {
            // Giữ nguyên "All" ở đầu, chỉ đẩy "Instructions Guide" xuống cuối
            var instr = _categories
                .FirstOrDefault(c => c.Equals("Instructions Guide", StringComparison.OrdinalIgnoreCase));

            if (instr != null)
            {
                _categories.Remove(instr);
                _categories.Add(instr);
            }
        }

    }
}