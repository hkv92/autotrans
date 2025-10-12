using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace cutV.Models
{
    /// <summary>
    /// Model để hiển thị thông tin video trong UI
    /// </summary>
    public class VideoInfoDisplay : INotifyPropertyChanged
    {
        private string _nameText = "";
        private string _fpsText = "";
        private string _resolutionText = "";
        private string _durationText = "";
        private string _fileSizeText = "";

        /// <summary>
        /// Hiển thị tên file
        /// </summary>
        public string NameText
        {
            get => _nameText;
            set => SetProperty(ref _nameText, value);
        }

        /// <summary>
        /// Hiển thị FPS
        /// </summary>
        public string FpsText
        {
            get => _fpsText;
            set => SetProperty(ref _fpsText, value);
        }

        /// <summary>
        /// Hiển thị độ phân giải
        /// </summary>
        public string ResolutionText
        {
            get => _resolutionText;
            set => SetProperty(ref _resolutionText, value);
        }

        /// <summary>
        /// Hiển thị thời lượng
        /// </summary>
        public string DurationText
        {
            get => _durationText;
            set => SetProperty(ref _durationText, value);
        }

        /// <summary>
        /// Hiển thị kích thước file
        /// </summary>
        public string FileSizeText
        {
            get => _fileSizeText;
            set => SetProperty(ref _fileSizeText, value);
        }



        /// <summary>
        /// Update thông tin từ VideoInfo
        /// </summary>
        /// <param name="videoInfo">Thông tin video</param>
        /// <param name="filePath">Đường dẫn file</param>
        public void UpdateFromVideoInfo(VideoInfo videoInfo, string filePath)
        {
            try
            {
                // Name (file name without extension)
                NameText = string.IsNullOrEmpty(filePath) ? "" : Path.GetFileNameWithoutExtension(filePath);

                // FPS
                FpsText = $"{videoInfo.FrameRate:F1} fps";

                // Resolution
                ResolutionText = videoInfo.Resolution;

                // Duration
                var duration = videoInfo.Duration;
                if (duration.TotalHours >= 1)
                    DurationText = $"{(int)duration.TotalHours}h{duration.Minutes}m{duration.Seconds}s";
                else if (duration.TotalMinutes >= 1)
                    DurationText = $"{duration.Minutes}m{duration.Seconds}s";
                else
                    DurationText = $"{duration.Seconds}s";

                // File Size
                if (videoInfo.FileSize > 0)
                {
                    var sizeInMB = videoInfo.FileSize / (1024.0 * 1024.0);
                    if (sizeInMB >= 1024)
                        FileSizeText = $"{sizeInMB / 1024:F1} GB";
                    else
                        FileSizeText = $"{sizeInMB:F1} MB";
                }
                else
                {
                    FileSizeText = "Không xác định";
                }


            }
            catch (Exception ex)
            {
                // Error state - reset to empty
                NameText = "";
                FpsText = "";
                ResolutionText = "";
                DurationText = "";
                FileSizeText = "";
            }
        }

        /// <summary>
        /// Reset về trạng thái mặc định
        /// </summary>
        public void Reset()
        {
            NameText = "";
            FpsText = "";
            ResolutionText = "";
            DurationText = "";
            FileSizeText = "";
        }

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        #endregion
    }
}
