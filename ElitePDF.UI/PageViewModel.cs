using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElitePDF.UI
{
    public class PageViewModel : INotifyPropertyChanged
    {
        public string DisplayName { get; set; }
        public BitmapImage Thumbnail { get; set; }
        public string SourceFilePath { get; set; } // Orijinal dosya yolu veya temp dosya
        public int PageNumber { get; set; } // PDF ise sayfa numarası, resim ise 1
        public string PdfId { get; set; } // Her PDF için benzersiz ID
        public Brush FrameColor { get; set; } // PDF'ye özel çerçeve rengi
        public bool IsSelected { get; set; } // Thumbnail üstü tik için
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
