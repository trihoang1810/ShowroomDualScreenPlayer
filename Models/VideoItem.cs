using System.ComponentModel;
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
                    if (File.Exists(imagePath))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.UriSource = new System.Uri(imagePath, System.UriKind.Absolute);
                        bitmap.DecodePixelWidth = 200; // Optimize thumbnail size
                        bitmap.EndInit();
                        bitmap.Freeze(); // Make it cross-thread accessible

                        Thumbnail = bitmap;
                        return;
                    }
                }
            }
            catch
            {
                // If thumbnail loading fails, leave it null
            }
        }
    }
}