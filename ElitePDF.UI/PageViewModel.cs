using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElitePDF.UI
{
    public class PageViewModel : INotifyPropertyChanged
    {
        public string DisplayName { get; set; }
        public BitmapImage Thumbnail { get; set; }
        public string SourceFilePath { get; set; } // Original file path or temp file
        public int PageNumber { get; set; } // Page number for PDF, 1 for images
        public string PdfId { get; set; } // Unique ID for each PDF
        public Brush FrameColor { get; set; } // PDF-specific frame color
        public bool IsSelected { get; set; } // For checkbox on thumbnail
        private bool _isChecked;
        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (_isChecked != value)
                {
                    _isChecked = value;
                    OnPropertyChanged(nameof(IsChecked));
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
