using System;
using System.Windows;

namespace SensiOX.UI
{
    public partial class App : Application
    {
        [STAThread]
        public static void Main()
        {
            var app = new App();
            var window = new MainWindow();
            app.Run(window);
        }

        public void InitializeComponent()
        {
        }
    }
}
