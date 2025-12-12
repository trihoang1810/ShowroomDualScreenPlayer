using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace ShowroomDualScreenPlayer.Models
{
    public class VideoItem : INotifyPropertyChanged
    {
        public string EnglishTitle { get; set; } = string.Empty;
        public string VietnameseTitle { get; set; } = string.Empty;
        private string _title = string.Empty;
        private string _path = string.Empty;
        private string _category = string.Empty;
        private BitmapImage? _thumbnail;

        // NEW: giữ thứ tự file theo số đầu dòng (1., 2., 3.…)
        private int _orderIndex = int.MaxValue;

        // NEW: tiêu đề gốc tiếng Anh (để map với CSV, không remove số)
        private string _englishTitle = string.Empty;

        // NEW: tiêu đề tiếng Việt (nếu muốn giữ cache lại)
        private string _vietnameseTitle = string.Empty;

        public string Title
        {
            get => _title;
            set
            {
                if (_title != value)
                {
                    _title = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Path
        {
            get => _path;
            set
            {
                if (_path != value)
                {
                    _path = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Category
        {
            get => _category;
            set
            {
                if (_category != value)
                {
                    _category = value;
                    OnPropertyChanged();
                }
            }
        }

        public BitmapImage? Thumbnail
        {
            get => _thumbnail;
            set
            {
                if (_thumbnail != value)
                {
                    _thumbnail = value;
                    OnPropertyChanged();
                }
            }
        }

        public int OrderIndex
        {
            get => _orderIndex;
            set
            {
                if (_orderIndex != value)
                {
                    _orderIndex = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void LoadThumbnail()
        {
            try
            {
                string directory = System.IO.Path.GetDirectoryName(_path) ?? string.Empty;
                string fileNameWithoutExtension = System.IO.Path.GetFileNameWithoutExtension(_path);

                string[] imageExtensions = { ".jpg", ".jpeg", ".png", ".bmp" };

                foreach (var ext in imageExtensions)
                {
                    string imagePath = System.IO.Path.Combine(directory, fileNameWithoutExtension + ext);
                    Debug.WriteLine($"Checking image path: {imagePath}");
                    if (File.Exists(imagePath))
                    {
                        Thumbnail = LoadBitmapFromPath(imagePath);
                        return;
                    }
                }

                var baseDirectory = System.AppDomain.CurrentDomain.BaseDirectory ?? string.Empty;
                var fallbackCandidates = new[]
                {
                    System.IO.Path.Combine(directory, "video_default.jpg"),
                    System.IO.Path.Combine(baseDirectory, "video_default.jpg"),
                    System.IO.Path.Combine(baseDirectory, "Images", "video_default.jpg")
                };

                foreach (var candidate in fallbackCandidates)
                {
                    Debug.WriteLine($"Checking fallback candidate: {candidate}");
                    if (File.Exists(candidate))
                    {
                        Thumbnail = LoadBitmapFromPath(candidate);
                        return;
                    }
                }

                var packUris = new[]
                {
                    "pack://application:,,,/video_default.jpg",
                    "pack://application:,,,/Images/video_default.jpg"
                };

                foreach (var uriString in packUris)
                {
                    Debug.WriteLine($"Trying pack URI: {uriString}");
                    try
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.UriSource = new Uri(uriString, UriKind.Absolute);
                        bitmap.DecodePixelWidth = 200;
                        bitmap.EndInit();
                        bitmap.Freeze();

                        Thumbnail = bitmap;
                        return;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Failed to load pack URI {uriString}: {ex.Message}");
                    }
                }

                Debug.WriteLine("No thumbnail found; leaving Thumbnail null.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadThumbnail failed: {ex.Message}");
            }
        }

        private static BitmapImage? LoadBitmapFromPath(string path)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.DecodePixelWidth = 200;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadBitmapFromPath failed for {path}: {ex.Message}");
                return null;
            }
        }
    }
}
