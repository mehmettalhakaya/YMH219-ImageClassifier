using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ImageClassifier.Core;

namespace ImageClassifier
{
    public partial class Form1 : Form
    {
        private ClassifierService classifier;
        private PredictionResult result;
        private string imagePath;
        private bool busy;
        private bool closingRequested;
        private double signatureAngle;

        public Form1()
        {
            InitializeComponent();
            DoubleBuffered = true;
            cmbOrnek.SelectedIndex = 0;
            Load += async delegate
            {
                tmrImza.Start();
                await LoadModelAsync(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Models", "shape-classifier.zip"));
            };
            btnGorsel.Click += async delegate
            {
                using (var dialog = new OpenFileDialog { Title = "Sınıflandırılacak görüntüyü seç", Filter = "Görüntüler|*.png;*.jpg;*.jpeg;*.bmp|Tüm dosyalar|*.*" })
                    if (dialog.ShowDialog(this) == DialogResult.OK) await LoadImageAsync(dialog.FileName);
            };
            btnOrnek.Click += async delegate
            {
                string[] names = { "daire.png", "kare.png", "ucgen.png" };
                if (cmbOrnek.SelectedIndex >= 0) await LoadImageAsync(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Examples", names[cmbOrnek.SelectedIndex]));
            };
            btnTahmin.Click += async delegate { await PredictAsync(); };
            btnModel.Click += async delegate
            {
                using (var dialog = new OpenFileDialog { Title = "Uyumlu ML.NET modelini seç", Filter = "ML.NET modeli (*.zip)|*.zip" })
                    if (dialog.ShowDialog(this) == DialogResult.OK) await LoadModelAsync(dialog.FileName);
            };
            btnKaydet.Click += delegate { SaveResult(); };
            btnTemizle.Click += delegate
            {
                Image previous = picGorsel.Image;
                picGorsel.Image = null;
                previous?.Dispose();
                imagePath = null;
                lblDosya.Text = "Görüntü seçilmedi";
                ClearResult();
                UpdateControls();
            };
            tmrImza.Tick += SignatureTick;
            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (busy) { e.Cancel = true; closingRequested = true; tmrImza.Stop(); return; }
                classifier?.Dispose();
                picGorsel.Image?.Dispose();
            };
            UpdateControls();
        }

        private async Task LoadModelAsync(string path)
        {
            if (busy) return;
            BeginWork("Model yükleniyor…");
            try
            {
                ClassifierService candidate = await Task.Run(() => new ClassifierService(path));
                if (closingRequested) { candidate.Dispose(); return; }
                ClassifierService previous = classifier;
                classifier = candidate;
                previous?.Dispose();
                ClearResult();
                lblDurum.Text = "Model hazır · 3 sınıf";
                lblModel.Text = Path.GetFileName(classifier.ModelPath);
            }
            catch (Exception error) when (ExpectedError(error))
            {
                lblDurum.Text = classifier == null ? "Model yüklenemedi · Model Yükle'yi kullanın" : "Yeni model yüklenemedi; mevcut model korunuyor";
                Warn(error.Message);
            }
            finally { EndWork(); }
        }

        private async Task LoadImageAsync(string path)
        {
            if (busy) return;
            BeginWork("Görüntü açılıyor…");
            try
            {
                Bitmap candidate = await Task.Run(() => ImageFeatures.LoadPreview(path));
                if (closingRequested) { candidate.Dispose(); return; }
                Image previous = picGorsel.Image;
                picGorsel.Image = candidate;
                previous?.Dispose();
                imagePath = path;
                lblDosya.Text = Path.GetFileName(path) + " · " + candidate.Width + " × " + candidate.Height;
                ClearResult();
                lblDurum.Text = "Görüntü hazır · Tahmin Et düğmesine basın";
            }
            catch (Exception error) when (ExpectedError(error))
            {
                lblDurum.Text = "Görüntü açılamadı";
                Warn("Geçerli bir PNG, JPG veya BMP dosyası seçin.\n\n" + error.Message);
            }
            finally { EndWork(); }
        }

        private async Task PredictAsync()
        {
            if (busy || classifier == null || picGorsel.Image == null) return;
            BeginWork("Tahmin yapılıyor…");
            try
            {
                using (var copy = new Bitmap(picGorsel.Image))
                {
                    PredictionResult prediction = await Task.Run(() => classifier.Predict(copy));
                    if (closingRequested) return;
                    result = prediction;
                    lblTahmin.Text = result.Label;
                    lblSkor.Text = "Skor: " + (result.Confidence * 100).ToString("F2") + " %";
                    lvSkorlar.Items.Clear();
                    foreach (ClassScore score in result.Scores)
                        lvSkorlar.Items.Add(new ListViewItem(new[] { score.Label, (score.Score * 100).ToString("F2") + " %" }));
                    lblDurum.Text = "Tahmin tamamlandı · " + result.Time.ToString("HH:mm:ss");
                }
            }
            catch (Exception error) when (ExpectedError(error)) { lblDurum.Text = "Tahmin tamamlanamadı"; Warn(error.Message); }
            finally { EndWork(); }
        }

        private void SaveResult()
        {
            if (result == null) return;
            using (var dialog = new SaveFileDialog { Title = "Tahmin sonucunu kaydet", Filter = "Metin dosyası (*.txt)|*.txt", DefaultExt = "txt", AddExtension = true, FileName = "tahmin-sonucu.txt" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                string temporary = Path.Combine(Path.GetDirectoryName(dialog.FileName), "." + Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    var text = new StringBuilder();
                    text.AppendLine("MTK Image Classifier").AppendLine("Görüntü: " + Path.GetFileName(imagePath));
                    text.AppendLine("Zaman: " + result.Time.ToString("yyyy-MM-dd HH:mm:ss"));
                    text.AppendLine("Tahmin: " + result.Label);
                    foreach (ClassScore score in result.Scores) text.AppendLine(score.Label + ": " + (score.Score * 100).ToString("F2") + " %");
                    text.AppendLine("Skorlar modelin üç sınıf arasındaki karşılaştırmasıdır; doğruluk garantisi değildir.");
                    File.WriteAllText(temporary, text.ToString(), new UTF8Encoding(false));
                    if (File.Exists(dialog.FileName)) File.Replace(temporary, dialog.FileName, null); else File.Move(temporary, dialog.FileName);
                    lblDurum.Text = "Tahmin TXT dosyasına kaydedildi";
                }
                catch (Exception error) when (ExpectedError(error)) { Warn("Sonuç kaydedilemedi. Başka bir konum seçin.\n\n" + error.Message); }
                finally
                {
                    try { if (File.Exists(temporary)) File.Delete(temporary); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private void ClearResult()
        {
            result = null;
            lblTahmin.Text = "—";
            lblSkor.Text = "Skor: —";
            lvSkorlar.Items.Clear();
        }
        private void BeginWork(string message) { busy = true; lblDurum.Text = message; UpdateControls(); }
        private void EndWork()
        {
            busy = false;
            if (closingRequested) { Close(); return; }
            UpdateControls();
        }
        private void UpdateControls()
        {
            btnGorsel.Enabled = !busy;
            btnModel.Enabled = !busy;
            btnOrnek.Enabled = !busy;
            cmbOrnek.Enabled = !busy;
            btnTahmin.Enabled = !busy && classifier != null && picGorsel.Image != null;
            btnKaydet.Enabled = !busy && result != null;
            btnTemizle.Enabled = !busy && picGorsel.Image != null;
            lblDurum.ForeColor = busy ? Color.DarkGoldenrod : classifier == null ? Color.SlateGray : Color.ForestGreen;
            foreach (Button button in new[] { btnGorsel, btnModel, btnOrnek, btnTahmin, btnKaydet, btnTemizle })
                button.BackColor = button.Enabled ? Color.MidnightBlue : Color.Gainsboro;
        }
        private void Warn(string message) { if (!closingRequested) MessageBox.Show(this, message, "Görüntü sınıflandırma", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        private static bool ExpectedError(Exception error)
        {
            return error is IOException || error is InvalidDataException || error is ArgumentException || error is InvalidOperationException ||
                error is UnauthorizedAccessException || error is NotSupportedException || error is OutOfMemoryException ||
                error is System.Runtime.InteropServices.ExternalException || error is TypeInitializationException || error is DllNotFoundException;
        }
        private void SignatureTick(object sender, EventArgs e)
        {
            const double turn = 2 * Math.PI;
            signatureAngle = (signatureAngle + 0.035) % turn;
            Color color = Color.FromArgb(Channel(signatureAngle), Channel(signatureAngle + turn / 3), Channel(signatureAngle + 2 * turn / 3));
            lblGitHub.ForeColor = color;
            lblImza.ForeColor = color;
        }
        private static int Channel(double angle) { return (int)Math.Round(95 + 55 * Math.Sin(angle)); }
    }
}
