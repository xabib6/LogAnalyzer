using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace LogAnalyzer
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Grid_Drop(object sender, DragEventArgs e)
        {
            List<IEnumerable<string>> result = new();
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

                foreach (string filePath in files)
                {
                    var logs = LogFileReader.ReadLogFilesFromZip(filePath);
                    result.Add(logs);
                }
                var newFile = files[0] + ".log";
                File.WriteAllLines(newFile, result.SelectMany(s => s));
                var analyzed = RequestPathAnalyzer.AnalyzeRequests(result.SelectMany(s => s));
                Result.ItemsSource = analyzed;
            }
        }
    }
}