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
        private string _title = string.Empty;
        private string _path = string.Empty;
        private string _category = string.Empty;
        private BitmapImage? _thumbnail;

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

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void LoadThumbnail()
        {
            try
            {
                // Tim file anh cung ten voi video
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

                // Fallback: nếu không tìm thấy thumbnail cùng tên, thử dùng "video_default.jpg"
                // Tìm theo thứ tự: cùng thư mục video -> exe root -> exe root/Images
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

                // Also try pack:// URIs if the image is included as a Resource in the project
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
                        // continue to next candidate
                    }
                }

                // Nếu vẫn không thấy, để Thumbnail là null (UI có thể hiển thị icon mặc định khác)
                Debug.WriteLine("No thumbnail found; leaving Thumbnail null.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadThumbnail failed: {ex.Message}");
                // If thumbnail loading fails, leave it null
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
                bitmap.DecodePixelWidth = 200; // Optimize thumbnail size
                bitmap.EndInit();
                bitmap.Freeze(); // Make it cross-thread accessible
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