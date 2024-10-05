using System;                               
using System.Collections.Generic;           
using System.Drawing;                       
using System.Linq;                          
using System.Windows.Forms;                 
using System.Windows.Forms.DataVisualization.Charting; 

namespace BilgisayarlaGorme
{
    public partial class Form1 : Form
    {
        // Histogram verilerini tutan dizi (0-255 arası gri değerlerin sayısı)
        private int[] currentHistogram;

        // Histogramdaki en büyük sütun değerini (piksel sayısı) saklamak için
        private int histogramMaxValue;

        // Histogramın oluşturulup oluşturulmadığını kontrol etmek için bir bayrak
        private bool histogramYapildi = false;

        public Form1()
        {
            InitializeComponent();
        }

        // "Resim Seç" butonu (button2) tıklandığında çalışır. Kullanıcının dosya seçmesini sağlar.
        private void button2_Click(object sender, EventArgs e)
        {
            // OpenFileDialog, kullanıcıya bir dosya seçme penceresi açar
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Title = "Bir Resim Seçin",                                   // Pencerenin başlığı
                Filter = "Resim Dosyaları|*.jpg;*.jpeg;*.png;*.bmp;*.gif"   // Kullanılabilecek dosya türleri
            };

            // Kullanıcı bir dosya seçip "OK" tuşuna basarsa
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                // Seçilen dosya yolundan bir Bitmap oluşturup pictureBox1'e atar
                pictureBox1.Image = new Bitmap(openFileDialog.FileName);
                pictureBox1.SizeMode = PictureBoxSizeMode.Zoom; // Resmin pictureBox'a sığacak şekilde ölçeklenmesi

                // Arayüzdeki diğer bileşenleri görünür hale getir
                button1.Visible = true;
                comboBox1.Visible = true;
                comboBox2.Visible = true;
                label1.Visible = true;
                label2.Visible = true;
                chart1.Visible = true;
                pictureBox2.Visible = true;

                // Önceki verileri sıfırla: 
                // başka bir resim seçilmiş olabilir, eski gösterilen sonuçlar temizlensin
                pictureBox2.Image = null;
                chart1.Series.Clear();
                comboBox1.SelectedIndex = -1;
                comboBox2.SelectedIndex = -1;

                // ListBox'ı görünür yap ve içeriğini temizle
                listBox1.Visible = true;
                listBox1.Items.Clear();

                // Seçilen resmin piksel sayısını hesapla (genişlik * yükseklik)
                Bitmap bmp = (Bitmap)pictureBox1.Image;
                int pixelCount = bmp.Width * bmp.Height;
                // Piksel sayısını listBox1'e ekle
                listBox1.Items.Add(pixelCount);

                // Hesaplanan piksel sayısını label12'de göster
                label12.Text = pixelCount.ToString();
            }
        }

        // "İşlem Yap" butonu (button1) tıklandığında çalışır. comboBox1'de seçilen işleme göre farklı işlemler gerçekleştirir.
        private void button1_Click(object sender, EventArgs e)
        {
            // Daha önce çizilmiş kırmızı çizgileri veya merkez noktalarını (CenterLine_ ile başlayan seri isimleri) siler
            RemoveCenterSeries();

            // comboBox1'de seçilmiş olan işlemin adını al (örn. "Gri Yap", "Histogram", "K-means Intensity" vb.)
            string secilenIslem = comboBox1.SelectedItem?.ToString();

            // Eğer hiçbir işlem seçilmemişse uyarı göster
            if (string.IsNullOrEmpty(secilenIslem))
            {
                MessageBox.Show("Lütfen bir işlem seçin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // K-means işlemi isimlerini bir dizi olarak sakla. Hangi işlemlerin K değerine ihtiyaç duyduğunu belirlemek için.
            var kmeansIslemleri = new[]
            {
                "K-means Intensity",
                "K-means Öklit RGB",
                "K-means Mahalanobis",
                "K-means Mahalanobis ND"
            };

            // Eğer seçilen işlem bu K-means işlemlerinden biriyse, comboBox2'den K değerini almamız gerek
            int kValue = 0;
            if (kmeansIslemleri.Contains(secilenIslem))
            {
                // comboBox2'de geçerli bir değer seçilmemişse veya parse edilemiyorsa uyarı
                if (comboBox2.SelectedIndex < 0 ||
                    !int.TryParse(comboBox2.SelectedItem?.ToString(), out kValue) ||
                    kValue < 1)
                {
                    MessageBox.Show("Bu işlem için geçerli bir K değeri seçmelisiniz!",
                                    "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Ayrıca K-means işleminden önce histogram oluşturulmuş mu kontrolü
                // (Kodda histogram verileri K-means için kullanılıyor mu? Burada kısıtlanmış.)
                if (!histogramYapildi)
                {
                    MessageBox.Show("Lütfen önce 'Histogram' işlemini uygulayın!",
                                    "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            // İşlem sonucunda dönen iterasyon sayısını saklayacağımız değişken
            int iterationCount = 0;

            // Seçilen işleme göre ilgili fonksiyonları çağır
            switch (secilenIslem)
            {
                case "Gri Yap":
                    // Resmi gri tonlara çevirir
                    GriYap();
                    break;

                case "Y Yap":
                    // Resmi YUV formatının Y (luma) bileşenine çevirir
                    YuvFormatinaCevir();
                    break;

                case "Histogram":
                    // Histogram oluşturur ve ekranda gösterir
                    HistogramGoster();
                    break;

                case "K-means Intensity":
                    // Tek boyutlu (gri değer) K-means kümeleme
                    iterationCount = KMeansIntensity((Bitmap)pictureBox1.Image, kValue);
                    label10.Text = comboBox2.SelectedItem.ToString();
                    label11.Text = iterationCount.ToString();
                    break;

                case "K-means Öklit RGB":
                    // RGB uzayında öklit mesafeli K-means kümeleme
                    iterationCount = KMeansRGB_Euclidean((Bitmap)pictureBox1.Image, kValue);
                    label10.Text = comboBox2.SelectedItem.ToString();
                    label11.Text = iterationCount.ToString();
                    break;

                case "K-means Mahalanobis":
                    // 1 boyutlu (gri) Mahalanobis mesafeli K-means kümeleme
                    iterationCount = KMeansMahalanobis((Bitmap)pictureBox1.Image, kValue);
                    label10.Text = comboBox2.SelectedItem.ToString();
                    label11.Text = iterationCount.ToString();
                    break;

                case "K-means Mahalanobis ND":
                    // 3 boyutlu (RGB) Mahalanobis mesafeli K-means kümeleme
                    iterationCount = KMeansMahalanobisND((Bitmap)pictureBox1.Image, kValue);
                    label10.Text = comboBox2.SelectedItem.ToString();
                    label11.Text = iterationCount.ToString();
                    break;

                case "Kenar Bulma":
                    // Basit Sobel benzeri kenar bulma işlemi
                    KenarBulma();
                    break;

                default:
                    // Hiçbir işlem eşleşmezse uyarı göster
                    MessageBox.Show("Geçersiz işlem seçildi.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    break;
            }
        }

        // Histogram üzerinde dikey kırmızı çizgi çizip, tepesine kırmızı nokta koyar
        private void DrawCenterLines(List<double> centers)
        {

            // Her merkez değeri için ayrı bir seri
            foreach (double cVal in centers)
            {
                // Merkez değeri integer'a yuvarlanır
                int x = (int)Math.Round(cVal);
                if (x < 0) x = 0;
                if (x > 255) x = 255;

                // Bu merkezde histogramın yüksekliği
                double yVal = currentHistogram[x];

                // Seri ismi (Unique olsun diye GUID kullanılıyor)
                string serName = "CenterLine_" + x + "_" + Guid.NewGuid().ToString().Substring(0, 6);
                var s = chart1.Series.Add(serName);

                // Çizgi serisi, kırmızı renkte, kesik çizgili
                s.ChartType = SeriesChartType.Line;
                s.Color = Color.Red;
                s.BorderDashStyle = ChartDashStyle.Dash;
                s.BorderWidth = 2;
                s.IsVisibleInLegend = false;

                // X ekseni sabit, Y ekseni 0'dan histogram tepe değerine kadar çizgi
                s.Points.AddXY(x, 0);
                s.Points.AddXY(x, yVal);

                // En üst noktaya kırmızı bir daire koy
                var topPoint = s.Points[1];
                topPoint.MarkerStyle = MarkerStyle.Circle;
                topPoint.MarkerColor = Color.Red;
                topPoint.MarkerSize = 5;
            }
        }

        // Histogram grafiği üzerine çizilmiş merkez çizgilerini (kırmızı) temizleyen fonksiyon
        private void RemoveCenterSeries()
        {
            // chart1 üzerindeki serileri sondan başa dolaşarak "CenterLine_" ile başlayanları bulur ve siler
            for (int i = chart1.Series.Count - 1; i >= 0; i--)
            {
                if (chart1.Series[i].Name.StartsWith("CenterLine_"))
                {
                    chart1.Series.RemoveAt(i);
                }
            }
        }


        // Basit bir kenar bulma fonksiyonu (Sobel benzeri filtreler kullanılıyor)
        private void KenarBulma()
        {
            // Eğer herhangi bir resim yüklenmemişse uyarı
            if (pictureBox1.Image == null)
            {
                MessageBox.Show("Önce bir resim yükleyin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Orijinal resmi Bitmap olarak al
            Bitmap original = new Bitmap(pictureBox1.Image);
            // Önce resmi griye çevir
            Bitmap grayImage = ResimDonustur(original, renk => (renk.R + renk.G + renk.B) / 3);

            // Sobel benzeri x ve y yönündeki kenar tespit çekirdekleri (kernel)
            int[,] kernelX = new int[,]
            {
                {  1,  1,  1 },
                {  0,  0,  0 },
                { -1, -1, -1 }
            };
            int[,] kernelY = new int[,]
            {
                {  1,  0, -1 },
                {  1,  0, -1 },
                {  1,  0, -1 }
            };

            // Çıktı resmi, griImage ile aynı boyutlarda
            Bitmap output = new Bitmap(grayImage.Width, grayImage.Height);

            // 1 piksel kenar bırakıyoruz (maskenin taşmaması için)
            for (int y = 1; y < grayImage.Height - 1; y++)
            {
                for (int x = 1; x < grayImage.Width - 1; x++)
                {
                    // Gx ve Gy başlangıçta 0
                    int Gx = 0, Gy = 0;

                    // 3x3 kernel dolaşımı
                    for (int ky = 0; ky < 3; ky++)
                    {
                        for (int kx = 0; kx < 3; kx++)
                        {
                            // Piksel değeri: maske uygulanacak piksel
                            int pikselDegeri = grayImage.GetPixel(x + kx - 1, y + ky - 1).R;
                            // kernelX ve kernelY'ye göre Gx ve Gy toplanır
                            Gx += kernelX[ky, kx] * pikselDegeri;
                             //trashold grandiat kullanma
                        }
                    }

                    // Kenar cevabı, sqrt(Gx^2 + Gy^2)
                    double edgeValue = Math.Sqrt(Gx * Gx + Gy * Gy);

                    // 0-255 aralığında sınırla
                    edgeValue = Math.Min(255, Math.Max(0, edgeValue));

                    // Çıkış resmine bu değeri koy
                    output.SetPixel(x, y, Color.FromArgb((int)edgeValue, (int)edgeValue, (int)edgeValue));
                }
            }

            // Sonuç resmi pictureBox2'de göster
            pictureBox2.Image = output;
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;
        }

        // Resmi griye çeviren fonksiyon: (R+G+B)/3
        private void GriYap()
        {
            // Eğer resim yüklenmemişse uyar
            if (pictureBox1.Image == null)
            {
                MessageBox.Show("Önce bir resim yükleyin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Resmi, her pikselin (R+G+B)/3 değeriyle yeniden oluştur
            pictureBox2.Image = ResimDonustur(
                new Bitmap(pictureBox1.Image),
                c => (c.R + c.G + c.B) / 3
            );
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;
        }

        // Resmi YUV formatının Y (luma) bileşenine dönüştürür (yaklaşık olarak 0.299R + 0.587G + 0.114B)
        private void YuvFormatinaCevir()
        {
            // Eğer resim yüklenmemişse uyar
            if (pictureBox1.Image == null)
            {
                MessageBox.Show("Önce bir resim yükleyin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Her pikselin Y bileşeni: 0.299R + 0.587G + 0.114B (en yaygın luma formülü)
            pictureBox2.Image = ResimDonustur(
                new Bitmap(pictureBox1.Image),
                c => (int)(0.299 * c.R + 0.587 * c.G + 0.114 * c.B)
            );
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;
        }

        // Histogram oluşturma ve gösterme
        private void HistogramGoster()
        {
            // Eğer resim yüklenmemişse uyar
            if (pictureBox1.Image == null)
            {
                MessageBox.Show("Önce bir resim yükleyin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Histogram çıkarmak için önce gri resme ihtiyaç var
            if (pictureBox2.Image == null)
            {
                MessageBox.Show("Lütfen önce 'Gri Yap' veya 'Y Yap' işlemini uygulayın!",
                                "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Orijinal resmi griye dönüştür (çünkü histogramda 0-255 gri değerler üzerinden hesap yapılacak)
            Bitmap original = new Bitmap(pictureBox1.Image);
            Bitmap yBitmap = ResimDonustur(
                original,
                c => (int)(0.299 * c.R + 0.587 * c.G + 0.114 * c.B)
            );

            // Histogram dizisini hesapla (0-255 arası değerler için piksel sayısı)
            int[] histogram = HistogramHesapla(yBitmap);
            // Mevcut histogramı sınıf değişkenlerine at
            currentHistogram = histogram;
            // En büyük histogram değerini bul
            histogramMaxValue = histogram.Max();

            // chart1 üzerindeki tüm serileri temizle
            chart1.Series.Clear();
            // Yeni bir seri ekle, adına "Histogram" diyelim
            var seri = chart1.Series.Add("Histogram");
            // Sütun tipi (Column) ile çizim
            seri.ChartType = SeriesChartType.Column;

            // 0'dan 255'e kadar histogram değerlerini grafe ekle
            for (int i = 0; i < histogram.Length; i++)
            {
                seri.Points.AddXY(i, histogram[i]);
            }

            // X eksenini 0-255 aralığına ayarla
            chart1.ChartAreas[0].AxisX.Minimum = 0;
            chart1.ChartAreas[0].AxisX.Maximum = 255;
            chart1.ChartAreas[0].AxisX.Interval = 50;

            // Y ekseninin aralığını ayarla (burada 1000 pikselde bir çizgi)
            chart1.ChartAreas[0].AxisY.Interval = 1000;

            // Yüksek histogram değerlerine uyacak şekilde bir üst sınır belirle
            int step = 1000;
            int upperBound = ((histogramMaxValue + step - 1) / step) * step;
            chart1.ChartAreas[0].AxisY.Maximum = upperBound;

            // Eksenleri yeniden ölçekle
            chart1.ChartAreas[0].RecalculateAxesScale();

            // Histogram yapıldı bayrağını true yap
            histogramYapildi = true;
        }

        // Verilen gri resmin histogramını (0-255 arası piksel sayısı) hesaplar
        private int[] HistogramHesapla(Bitmap griResim)
        {
            // 256 elemanlı bir dizi (0-255) için
            int[] histogram = new int[256];
            for (int y = 0; y < griResim.Height; y++)
            {
                for (int x = 0; x < griResim.Width; x++)
                {
                    // Pikselin (R) değeri (gri resimde R=G=B zaten aynı)
                    Color renk = griResim.GetPixel(x, y);
                    histogram[renk.R]++;
                }
            }
            return histogram;
        }

        // Genel dönüştürme fonksiyonu: orijinal resmin her pikselini, renkDonusum fonksiyonu ile dönüştürür.
        // renkDonusum, pikselin alacağı gri değerini hesaplar.
        private Bitmap ResimDonustur(Bitmap originalResim, Func<Color, int> renkDonusum)
        {
            // Yeni Bitmap, orijinalle aynı boyutta
            Bitmap yeniResim = new Bitmap(originalResim.Width, originalResim.Height);

            // Tüm pikselleri dolaşarak renkDonusum ile yeni değer oluşturur
            for (int y = 0; y < originalResim.Height; y++)
            {
                for (int x = 0; x < originalResim.Width; x++)
                {
                    // Orijinal piksel rengi
                    Color renk = originalResim.GetPixel(x, y);
                    // renkDonusum ile hesaplanan yeni gri değeri
                    int yeniDeger = renkDonusum(renk);
                    // Bu değerle yeni pikseli set eder
                    yeniResim.SetPixel(x, y, Color.FromArgb(yeniDeger, yeniDeger, yeniDeger));
                }
            }
            return yeniResim;
        }

        // -- 1) K-means Intensity (tek boyutlu gri değer) --
        private int KMeansIntensity(Bitmap original, int k)
        {
            // Eğer resim yoksa 0 döndür
            if (original == null) return 0;

            int width = original.Width, height = original.Height;

            // Tüm piksellerin gri değerlerini bir listeye al
            List<int> intensities = new List<int>(width * height);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Piksel rengi
                    Color pix = original.GetPixel(x, y);
                    // Gri değer: (R+G+B)/3
                    int gray = (pix.R + pix.G + pix.B) / 3;
                    intensities.Add(gray);
                }
            }

            // Rastgele bir nesne
            Random rnd = new Random();
            // K tane merkez (cluster center) oluştur
            int[] centers = new int[k];
            // Başlangıçta 0-256 arası rastgele değerler
            for (int i = 0; i < k; i++)
                centers[i] = rnd.Next(0, 256);

            // Her pikselin hangi cluster'a ait olduğunu tutan dizi
            int[] clusterOf = new int[intensities.Count];
            bool changed;           // Her iterasyonda değişiklik olup olmadığını tutar
            int iteration = 0;      // Iterasyon sayısı

            // K-means döngüsü
            do
            {
                iteration++;
                changed = false;

                // 1. Aşama: Her piksel en yakın merkeze atanır
                for (int i = 0; i < intensities.Count; i++)
                {
                    int val = intensities[i];
                    int minIndex = 0;
                    int minDist = Math.Abs(val - centers[0]);

                    // Tüm merkezlere bakıp en küçük mesafeyi bul
                    for (int j = 1; j < k; j++)
                    {
                        int dist = Math.Abs(val - centers[j]);
                        if (dist < minDist)
                        {
                            minDist = dist;
                            minIndex = j;
                        }
                    }

                    // Önceki cluster'dan farklıysa changed = true
                    if (clusterOf[i] != minIndex)
                    {
                        clusterOf[i] = minIndex;
                        changed = true;
                    }
                }

                // 2. Aşama: Yeni merkezleri hesapla (küme içindeki değerlerin ortalaması)
                int[] sum = new int[k];
                int[] count = new int[k];

                for (int i = 0; i < intensities.Count; i++)
                {
                    sum[clusterOf[i]] += intensities[i];
                    count[clusterOf[i]]++;
                }

                for (int i = 0; i < k; i++)
                {
                    if (count[i] > 0) centers[i] = sum[i] / count[i];
                }

            } while (changed);

            // Yeni resmi oluştur. Her pikselin küme merkez rengini ata
            Bitmap yeni = new Bitmap(width, height);
            int idx = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int cIndex = clusterOf[idx++];
                    int cVal = centers[cIndex];
                    // Değerin 0-255 aralığında kalmasını garanti et
                    cVal = Math.Max(0, Math.Min(255, cVal));
                    yeni.SetPixel(x, y, Color.FromArgb(cVal, cVal, cVal));
                }
            }
            // Sonucu pictureBox2'de göster
            pictureBox2.Image = yeni;
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;

            // Her kümenin piksel sayısı ve merkez değeri
            int[] finalCount = new int[k];
            for (int i = 0; i < intensities.Count; i++)
            {
                finalCount[clusterOf[i]]++;
            }

            // listBox2'yi temizle
            listBox2.Items.Clear();
            // Her kümenin piksel sayısı ve merkezin gri değerini ekrana bas
            for (int i = 0; i < k; i++)
            {
                int val = centers[i];
                listBox2.Items.Add($"{finalCount[i]}    {val}");
            }

            // Küme merkezlerini histogram üzerinde dikey çizgiyle göster
            List<double> cList = centers.Select(c => (double)c).ToList();
            DrawCenterLines(cList);

            // Yapılan iterasyon sayısını döndür
            return iteration;
        }

        // -- 2) K-means RGB (Öklit uzaklık) --
        private int KMeansRGB_Euclidean(Bitmap original, int k)
        {
            // Resim yoksa 0z
            if (original == null) return 0;

            int width = original.Width;
            int height = original.Height;

            // Tüm piksellerin renklerini listeye at
            List<Color> pixels = new List<Color>(width * height);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels.Add(original.GetPixel(x, y));
                }
            }

            // K tane rastgele renk merkez
            Random rnd = new Random();
            List<Color> centers = new List<Color>();
            for (int i = 0; i < k; i++)
            {
                centers.Add(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)));
            }

            // Hangi piksel hangi kümede?
            int[] clusterOf = new int[pixels.Count];
            int iteration = 0;
            bool changed;

            // K-means döngüsü
            do
            {
                iteration++;
                changed = false;

                // 1. Aşama: En yakın renk merkezine ata
                for (int i = 0; i < pixels.Count; i++)
                {
                    Color p = pixels[i];
                    double minDist = ColorDistanceEuclidean(p, centers[0]);
                    int minIndex = 0;

                    for (int j = 1; j < k; j++)
                    {
                        double dist = ColorDistanceEuclidean(p, centers[j]);
                        if (dist < minDist)
                        {
                            minDist = dist;
                            minIndex = j;
                        }
                    }

                    if (clusterOf[i] != minIndex)
                    {
                        clusterOf[i] = minIndex;
                        changed = true;
                    }
                }

                // 2. Aşama: Yeni merkezleri hesapla (r,g,b ortalama)
                int[] sumR = new int[k];
                int[] sumG = new int[k];
                int[] sumB = new int[k];
                int[] count = new int[k];

                // Her piksel kümesine göre RGB değerlerini topla
                for (int i = 0; i < pixels.Count; i++)
                {
                    int cIndex = clusterOf[i];
                    sumR[cIndex] += pixels[i].R;
                    sumG[cIndex] += pixels[i].G;
                    sumB[cIndex] += pixels[i].B;
                    count[cIndex]++;
                }

                // Ortalama alarak yeni merkezleri bul
                for (int i = 0; i < k; i++)
                {
                    if (count[i] > 0)
                    {
                        int r = sumR[i] / count[i];
                        int g = sumG[i] / count[i];
                        int b = sumB[i] / count[i];
                        centers[i] = Color.FromArgb(r, g, b);
                    }
                }
            } while (changed);

            // Yeni resmi oluştur
            Bitmap yeni = new Bitmap(width, height);
            int idx = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    yeni.SetPixel(x, y, centers[clusterOf[idx++]]);
                }
            }
            pictureBox2.Image = yeni;
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;

            // Küme piksel sayıları ve merkezlerin RGB değerleri
            int[] finalCount = new int[k];
            for (int i = 0; i < clusterOf.Length; i++)
            {
                finalCount[clusterOf[i]]++;
            }

            // listBox2'yi temizle ve her küme için bilgi ekle
            listBox2.Items.Clear();
            for (int i = 0; i < k; i++)
            {
                Color c = centers[i];
                listBox2.Items.Add($"{finalCount[i]}     {c.R}     {c.G}     {c.B}");
            }

            // Merkezleri gri değere çevir ve histogramda göster
            List<double> grayCenters = new List<double>();
            for (int i = 0; i < k; i++)
            {
                double g = 0.299 * centers[i].R + 0.587 * centers[i].G + 0.114 * centers[i].B;
                g = Math.Max(0, Math.Min(255, g));
                grayCenters.Add(g);
            }
            DrawCenterLines(grayCenters);

            return iteration;
        }

        // İki renk arasındaki öklit mesafe
        private double ColorDistanceEuclidean(Color c1, Color c2)
        {
            double dr = c1.R - c2.R;
            double dg = c1.G - c2.G;
            double db = c1.B - c2.B;
            return Math.Sqrt(dr * dr + dg * dg + db * db);
        }

        // -- 3) K-means Mahalanobis (1D gri) --
        private int KMeansMahalanobis(Bitmap original, int k)
        {
            if (original == null) return 0;

            int width = original.Width;
            int height = original.Height;
            List<int> intensities = new List<int>(width * height);

            // Tüm piksel gri değerlerini al
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color pix = original.GetPixel(x, y);
                    int gray = (pix.R + pix.G + pix.B) / 3;
                    intensities.Add(gray);
                }
            }

            Random rnd = new Random();
            double[] centers = new double[k];
            // Başlangıç merkez değerleri
            for (int i = 0; i < k; i++)
            {
                centers[i] = rnd.Next(0, 256);
            }

            int[] clusterOf = new int[intensities.Count];
            bool changed;
            int iteration = 0;

            do
            {
                iteration++;
                changed = false;

                // 1. Her pikseli en yakın merkezine ata (Mahalanobis1D ile)
                for (int i = 0; i < intensities.Count; i++)
                {
                    double val = intensities[i];
                    double minDist = Mahalanobis1D(val, centers[0], 1.0);
                    int minIndex = 0;

                    for (int j = 1; j < k; j++)
                    {
                        double dist = Mahalanobis1D(val, centers[j], 1.0);
                        if (dist < minDist)
                        {
                            minDist = dist;
                            minIndex = j;
                        }
                    }

                    if (clusterOf[i] != minIndex)
                    {
                        clusterOf[i] = minIndex;
                        changed = true;
                    }
                }

                // 2. Yeni merkezler hesaplanır
                double[] sum = new double[k];
                int[] count = new int[k];
                for (int i = 0; i < intensities.Count; i++)
                {
                    sum[clusterOf[i]] += intensities[i];
                    count[clusterOf[i]]++;
                }
                for (int i = 0; i < k; i++)
                {
                    if (count[i] > 0)
                    {
                        centers[i] = sum[i] / count[i];
                    }
                }
            } while (changed);

            // Yeni resmi oluştur
            Bitmap yeni = new Bitmap(width, height);
            int idx2 = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int cIndex = clusterOf[idx2++];
                    int cVal = (int)Math.Round(centers[cIndex]);
                    cVal = Math.Max(0, Math.Min(255, cVal));
                    yeni.SetPixel(x, y, Color.FromArgb(cVal, cVal, cVal));
                }
            }
            pictureBox2.Image = yeni;
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;

            // Sonuç bilgileri (küme piksel sayıları ve merkez değerleri)
            int[] finalCount = new int[k];
            for (int i = 0; i < intensities.Count; i++)
            {
                finalCount[clusterOf[i]]++;
            }

            listBox2.Items.Clear();
            for (int i = 0; i < k; i++)
            {
                int val = (int)Math.Round(centers[i]);
                val = Math.Max(0, Math.Min(255, val));
                listBox2.Items.Add($"{finalCount[i]}    {val}");
            }

            // Merkezleri histogramda göster
            List<double> listC = centers.ToList();
            DrawCenterLines(listC);

            return iteration;
        }

        // 1 boyutlu Mahalanobis mesafesi fonksiyonu
        private double Mahalanobis1D(double x, double mu, double variance)
        {
            // 1 boyut için Mahalanobis = mutlak değer((x - mu) / sigma)
            return Math.Abs((x - mu) / Math.Sqrt(variance));
        }

        // -- 4) K-means Mahalanobis ND (RGB, 3 boyutlu) --
        private int KMeansMahalanobisND(Bitmap original, int k)
        {
            if (original == null) return 0;

            int width = original.Width;
            int height = original.Height;

            // RGB piksel değerlerini double[] olarak saklayan liste
            List<double[]> pixels = new List<double[]>(width * height);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color c = original.GetPixel(x, y);
                    pixels.Add(new double[] { c.R, c.G, c.B });
                }
            }

            Random rnd = new Random();
            // K merkez oluştur. Her merkez [R, G, B] şeklinde
            List<double[]> centers = new List<double[]>(k);
            for (int i = 0; i < k; i++)
            {
                centers.Add(new double[]
                {
                    rnd.Next(256),
                    rnd.Next(256),
                    rnd.Next(256)
                });
            }

            // Hangi piksel hangi cluster'a ait
            int[] clusterOf = new int[pixels.Count];

            // K tane kovaryans matris listesi
            List<double[,]> covariances = new List<double[,]>(k);
            for (int i = 0; i < k; i++)
            {
                covariances.Add(IdentityMatrix(3)); // Başlangıçta 3x3 birim matris
            }

            int iteration = 0;
            bool changed;
            int maxIter = 20; // Sınırlandırma amaçlı maximum iterasyon sayısı

            // K-means döngüsü (Mahalanobis mesafe)
            for (int iter = 0; iter < maxIter; iter++)
            {
                iteration++;
                changed = false;

                // 1. Aşama: Pikseli en yakın merkeze (Mahalanobis mesafe) ata
                for (int i = 0; i < pixels.Count; i++)
                {
                    double[] p = pixels[i];
                    double minDist = MahalanobisDistance(p, centers[0], covariances[0]);
                    int minIndex = 0;

                    for (int j = 1; j < k; j++)
                    {
                        double dist = MahalanobisDistance(p, centers[j], covariances[j]);
                        if (dist < minDist)
                        {
                            minDist = dist;
                            minIndex = j;
                        }
                    }

                    if (clusterOf[i] != minIndex)
                    {
                        clusterOf[i] = minIndex;
                        changed = true;
                    }
                }

                // Eğer hiçbir değişiklik olmadıysa erken sonlandır
                if (!changed) break;

                // 2. Yeni ortalamaları hesapla
                double[][] sumVec = new double[k][];
                int[] count = new int[k];
                for (int cIdx = 0; cIdx < k; cIdx++)
                {
                    sumVec[cIdx] = new double[3];
                }

                for (int i = 0; i < pixels.Count; i++)
                {
                    int cIdx = clusterOf[i];
                    double[] p = pixels[i];
                    sumVec[cIdx][0] += p[0];
                    sumVec[cIdx][1] += p[1];
                    sumVec[cIdx][2] += p[2];
                    count[cIdx]++;
                }

                for (int cIdx = 0; cIdx < k; cIdx++)
                {
                    if (count[cIdx] > 0)
                    {
                        centers[cIdx][0] = sumVec[cIdx][0] / count[cIdx];
                        centers[cIdx][1] = sumVec[cIdx][1] / count[cIdx];
                        centers[cIdx][2] = sumVec[cIdx][2] / count[cIdx];
                    }
                }

                // 3. Kovaryans matrisleri güncelle
                for (int cIdx = 0; cIdx < k; cIdx++)
                {
                    // Eğer kümede 1 piksel veya daha az varsa, kovaryans birim matris kalsın
                    if (count[cIdx] < 2)
                    {
                        covariances[cIdx] = IdentityMatrix(3);
                        continue;
                    }

                    double[] mean = centers[cIdx];
                    double[,] cov = new double[3, 3];

                    // Kümedeki her piksel için (x - mean) * (x - mean)^T topla
                    for (int i = 0; i < pixels.Count; i++)
                    {
                        if (clusterOf[i] == cIdx)
                        {
                            double[] p = pixels[i];
                            double[] diff = new double[]
                            {
                                p[0] - mean[0],
                                p[1] - mean[1],
                                p[2] - mean[2]
                            };

                            for (int r = 0; r < 3; r++)
                            {
                                for (int c = 0; c < 3; c++)
                                {
                                    cov[r, c] += diff[r] * diff[c];
                                }
                            }
                        }
                    }

                    // Ortalamalar alarak kovaryans
                    for (int r = 0; r < 3; r++)
                    {
                        for (int c = 0; c < 3; c++)
                        {
                            cov[r, c] /= count[cIdx];
                        }
                    }

                    // Matrisi singular olmaktan korumak için küçük bir değer eklenir
                    cov[0, 0] += 1e-3;
                    cov[1, 1] += 1e-3;
                    cov[2, 2] += 1e-3;

                    // 3x3 matrisin tersini al
                    double[,] invCov = Invert3x3(cov);
                    covariances[cIdx] = invCov;
                }
            }

            // Yeni resmi oluştur
            Bitmap yeni = new Bitmap(width, height);
            int idx2 = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int cIdx = clusterOf[idx2++];
                    double[] cc = centers[cIdx];
                    // R,G,B'yi tamsayıya yuvarla
                    int rV = (int)Math.Round(cc[0]);
                    int gV = (int)Math.Round(cc[1]);
                    int bV = (int)Math.Round(cc[2]);

                    // 0-255 aralığında sınırla
                    rV = Math.Max(0, Math.Min(255, rV));
                    gV = Math.Max(0, Math.Min(255, gV));
                    bV = Math.Max(0, Math.Min(255, bV));

                    yeni.SetPixel(x, y, Color.FromArgb(rV, gV, bV));
                }
            }
            pictureBox2.Image = yeni;
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;

            // Sonuçları listBox2'ye yaz
            int[] finalCount2 = new int[k];
            for (int i = 0; i < clusterOf.Length; i++)
            {
                finalCount2[clusterOf[i]]++;
            }
            listBox2.Items.Clear();
            for (int i = 0; i < k; i++)
            {
                double[] cc = centers[i];
                listBox2.Items.Add($"{finalCount2[i]} {(int)cc[0]} {(int)cc[1]} {(int)cc[2]}");
            }

            // Merkezleri gri dönüştürüp histogramda göster
            List<double> grayCenters = new List<double>();
            for (int i = 0; i < k; i++)
            {
                double[] col = centers[i];
                double gri = 0.299 * col[0] + 0.587 * col[1] + 0.114 * col[2];
                gri = Math.Max(0, Math.Min(255, gri));
                grayCenters.Add(gri);
            }
            DrawCenterLines(grayCenters);

            return iteration;
        }


        // 3 boyutlu Mahalanobis mesafesi: (x-mean)^T * invCov * (x-mean)
        private double MahalanobisDistance(double[] x, double[] mean, double[,] invCov)
        {
            double[] diff = new double[3];
            for (int i = 0; i < 3; i++)
            {
                diff[i] = x[i] - mean[i];
            }

            double[] temp = new double[3];
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    temp[i] += invCov[i, j] * diff[j];
                }
            }

            double dist = 0;
            for (int i = 0; i < 3; i++)
            {
                dist += diff[i] * temp[i];
            }
            return Math.Sqrt(dist);
        }

        // n x n (burada 3 x 3) birim matris döndürür
        private double[,] IdentityMatrix(int n)
        {
            double[,] m = new double[n, n];
            for (int i = 0; i < n; i++)
            {
                m[i, i] = 1.0;
            }
            return m;
        }

        // 3x3 matrisin tersini alır (determinant ve adjoint yöntemi)
        private double[,] Invert3x3(double[,] a)
        {
            double a00 = a[0, 0], a01 = a[0, 1], a02 = a[0, 2];
            double a10 = a[1, 0], a11 = a[1, 1], a12 = a[1, 2];
            double a20 = a[2, 0], a21 = a[2, 1], a22 = a[2, 2];

            // Determinant hesapla
            double det = a00 * (a22 * a11 - a12 * a21)
                       - a01 * (a22 * a10 - a12 * a20)
                       + a02 * (a21 * a10 - a11 * a20);

            // Determinant çok küçükse (singular matris) birim matris döndür
            if (Math.Abs(det) < 1e-12)
            {
                return IdentityMatrix(3);
            }

            double invDet = 1.0 / det;
            double[,] inv = new double[3, 3];

            inv[0, 0] = (a22 * a11 - a12 * a21) * invDet;
            inv[0, 1] = -(a22 * a01 - a02 * a21) * invDet;
            inv[0, 2] = (a12 * a01 - a02 * a11) * invDet;

            inv[1, 0] = -(a22 * a10 - a12 * a20) * invDet;
            inv[1, 1] = (a22 * a00 - a02 * a20) * invDet;
            inv[1, 2] = -(a12 * a00 - a02 * a10) * invDet;

            inv[2, 0] = (a21 * a10 - a11 * a20) * invDet;
            inv[2, 1] = -(a21 * a00 - a01 * a20) * invDet;
            inv[2, 2] = (a11 * a00 - a01 * a10) * invDet;

            return inv;
        }

    }
}
