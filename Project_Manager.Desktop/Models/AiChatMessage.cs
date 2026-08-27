using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Project_Manager.Desktop.Models
{
    public sealed class AiChatMessage :
        INotifyPropertyChanged
    {
        private string _text =
            string.Empty;

        public bool IsUser { get; set; }

        public string Sender =>
            IsUser
                ? "You"
                : "Local AI";

        public string Text
        {
            get => _text;

            set
            {
                if (_text == value)
                {
                    return;
                }

                _text = value;
                OnPropertyChanged();
            }
        }

        public DateTime Timestamp { get; set; } =
            DateTime.Now;

        public event PropertyChangedEventHandler?
            PropertyChanged;

        private void OnPropertyChanged(
            [CallerMemberName]
            string? propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(
                    propertyName));
        }
    }
}