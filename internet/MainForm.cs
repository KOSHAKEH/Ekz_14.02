using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SQLite;

namespace DownloadManager
{
    public partial class MainForm : Form
    {
        private TextBox txtUrl;
        private TextBox txtSavePath;
        private TextBox txtThreads;
        private TextBox txtTags;
        private TextBox txtSearchTag;

        private Button btnStart;
        private Button btnBrowsePath;
        private Button btnPause;
        private Button btnResume;
        private Button btnStop;
        private Button btnDeleteCurrent;

        private Button btnSearch;
        private Button btnRename;
        private Button btnMove;
        private Button btnDeleteFile;

        private ListBox lstCurrent;
        private ListBox lstSuccessful;
        private ListBox lstFailed;
        private ListBox lstSearchResults;

        private List<DownloadTask> currentDownloads = new List<DownloadTask>();
        private List<DownloadHistory> successfulDownloads = new List<DownloadHistory>();
        private List<DownloadHistory> failedDownloads = new List<DownloadHistory>();

        private string dbConnectionString = "Data Source=downloads.db;Version=3;";

        public MainForm()
        {
            InitializeUI();
            InitializeDatabase();
            LoadHistory();
            UpdateLists();
        }

        private void InitializeUI()
        {
            this.Text = "Менеджер загрузок";
            this.Size = new Size(1150, 1150);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            int margin = 12;
            int labelWidth = 110;
            int controlLeft = margin + labelWidth + margin;
            int currentY = margin;

            AddLabel("Ссылка:", margin, currentY);
            txtUrl = AddTextBox(controlLeft, currentY, 780);
            currentY += 36;

            AddLabel("Сохранить в:", margin, currentY);
            txtSavePath = AddTextBox(controlLeft, currentY, 680);
            txtSavePath.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

            btnBrowsePath = new Button
            {
                Text = "...",
                Location = new Point(controlLeft + 690, currentY - 2),
                Size = new Size(40, 26),
                Font = new Font("Segoe UI", 9f)
            };
            btnBrowsePath.Click += BtnBrowsePath_Click;
            this.Controls.Add(btnBrowsePath);
            currentY += 36;

            AddLabel("Потоков:", margin, currentY);
            txtThreads = AddTextBox(controlLeft, currentY, 60);
            txtThreads.Text = "4";
            currentY += 36;

            AddLabel("Тег:", margin, currentY);
            txtTags = AddTextBox(controlLeft, currentY, 780);
            currentY += 42;

            btnStart = AddButton("Начать", controlLeft, currentY, 110);
            btnStart.Click += BtnStart_Click;

            btnPause = AddButton("Пауза", controlLeft + 130, currentY, 110);
            btnPause.Click += BtnPause_Click;

            btnResume = AddButton("Возобновить", controlLeft + 260, currentY, 110);
            btnResume.Click += BtnResume_Click;

            btnStop = AddButton("Остановить", controlLeft + 390, currentY, 110);
            btnStop.Click += BtnStop_Click;

            btnDeleteCurrent = AddButton("Удалить", controlLeft + 520, currentY, 110);
            btnDeleteCurrent.Click += BtnDeleteCurrent_Click;

            currentY += 50;

            int listHeight = 180;

            AddSectionLabel("Текущие загрузки", margin, currentY);
            lstCurrent = AddListBox(margin, currentY + 22, 1000, listHeight);
            currentY += listHeight + 36;

            AddSectionLabel("Успешные загрузки", margin, currentY);
            lstSuccessful = AddListBox(margin, currentY + 22, 1000, listHeight);
            currentY += listHeight + 36;

            AddSectionLabel("Неудавшиеся загрузки", margin, currentY);
            lstFailed = AddListBox(margin, currentY + 22, 1000, listHeight - 30);
            currentY += listHeight;

            btnRename = AddButton("Переименовать", margin + 20, currentY + 10, 140);
            btnRename.Click += BtnRename_Click;

            btnMove = AddButton("Переместить", margin + 180, currentY + 10, 140);
            btnMove.Click += BtnMove_Click;

            btnDeleteFile = AddButton("Удалить файл", margin + 340, currentY + 10, 140);
            btnDeleteFile.Click += BtnDeleteFile_Click;

            currentY += 50;

            AddSectionLabel("Поиск по тегам", margin, currentY);
            txtSearchTag = AddTextBox(margin + 120, currentY, 300);
            btnSearch = AddButton("Найти", margin + 440, currentY - 2, 100);
            btnSearch.Click += BtnSearch_Click;

            lstSearchResults = AddListBox(margin, currentY + 30, 1000, 140);
        }

        private void AddLabel(string text, int x, int y)
        {
            var lbl = new Label
            {
                Text = text,
                Location = new Point(x, y + 4),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5f)
            };
            this.Controls.Add(lbl);
        }

        private void AddSectionLabel(string text, int x, int y)
        {
            var lbl = new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 40, 40)
            };
            this.Controls.Add(lbl);
        }

        private TextBox AddTextBox(int x, int y, int width)
        {
            var tb = new TextBox
            {
                Location = new Point(x, y),
                Width = width,
                Font = new Font("Segoe UI", 10f)
            };
            this.Controls.Add(tb);
            return tb;
        }

        private Button AddButton(string text, int x, int y, int width)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 32),
                Font = new Font("Segoe UI", 9.5f),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(240, 240, 240)
            };
            this.Controls.Add(btn);
            return btn;
        }

        private ListBox AddListBox(int x, int y, int width, int height)
        {
            var lb = new ListBox
            {
                Location = new Point(x, y),
                Size = new Size(width, height),
                Font = new Font("Segoe UI", 10f),
                BorderStyle = BorderStyle.FixedSingle
            };
            this.Controls.Add(lb);
            return lb;
        }

        private void BtnBrowsePath_Click(object sender, EventArgs e)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    txtSavePath.Text = fbd.SelectedPath;
                }
            }
        }

        private void InitializeDatabase()
        {
            if (!File.Exists("downloads.db"))
            {
                SQLiteConnection.CreateFile("downloads.db");
            }

            using (var conn = new SQLiteConnection(dbConnectionString))
            {
                conn.Open();
                string sql = @"CREATE TABLE IF NOT EXISTS Downloads (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                FileName TEXT,
                                Path TEXT,
                                Tags TEXT,
                                Status TEXT,
                                Date DATETIME
                              );";
                using (var cmd = new SQLiteCommand(sql, conn)) cmd.ExecuteNonQuery();
            }
        }

        private void LoadHistory()
        {
            using (var conn = new SQLiteConnection(dbConnectionString))
            {
                conn.Open();

                string sqlSuccess = "SELECT * FROM Downloads WHERE Status = 'Success';";
                using (var cmd = new SQLiteCommand(sqlSuccess, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        successfulDownloads.Add(new DownloadHistory
                        {
                            FileName = reader["FileName"].ToString(),
                            Path = reader["Path"].ToString(),
                            Tags = reader["Tags"]?.ToString() ?? "",
                            Date = DateTime.Parse(reader["Date"].ToString())
                        });
                    }
                }

                string sqlFailed = "SELECT * FROM Downloads WHERE Status = 'Failed';";
                using (var cmd = new SQLiteCommand(sqlFailed, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        failedDownloads.Add(new DownloadHistory
                        {
                            FileName = reader["FileName"].ToString(),
                            Path = reader["Path"].ToString(),
                            Tags = reader["Tags"]?.ToString() ?? "",
                            Date = DateTime.Parse(reader["Date"].ToString())
                        });
                    }
                }
            }
        }

        private void BtnStart_Click(object sender, EventArgs e)
        {
            string url = txtUrl.Text.Trim();
            string savePath = txtSavePath.Text.Trim();
            string tagsInput = txtTags.Text.Trim();

            if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(savePath))
            {
                MessageBox.Show("Укажите ссылку и путь сохранения.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!int.TryParse(txtThreads.Text, out int threadCount) || threadCount < 1)
            {
                MessageBox.Show("Количество потоков должно быть числом ≥ 1", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }


            if (Directory.Exists(savePath))
            {
                string fileName = Path.GetFileName(url) ?? "download";
                if (string.IsNullOrEmpty(fileName)) fileName = "file_" + DateTime.Now.Ticks;
                savePath = Path.Combine(savePath, fileName);
            }

            var task = new DownloadTask(url, savePath, threadCount);
            if (!string.IsNullOrWhiteSpace(tagsInput))
            {
                task.Tags = tagsInput.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                     .Select(t => t.Trim()).ToList();
            }

            currentDownloads.Add(task);
            task.Start(this);
            UpdateLists();
        }

        private void BtnPause_Click(object sender, EventArgs e)
        {
            if (lstCurrent.SelectedIndex >= 0)
                currentDownloads[lstCurrent.SelectedIndex].Pause();
        }

        private void BtnResume_Click(object sender, EventArgs e)
        {
            if (lstCurrent.SelectedIndex >= 0)
                currentDownloads[lstCurrent.SelectedIndex].Resume();
        }

        private void BtnStop_Click(object sender, EventArgs e)
        {
            if (lstCurrent.SelectedIndex < 0) return;

            var task = currentDownloads[lstCurrent.SelectedIndex];
            task.Stop();
            currentDownloads.Remove(task);
            AddToHistory(task, "Failed");
            UpdateLists();
        }

        private void BtnDeleteCurrent_Click(object sender, EventArgs e)
        {
            if (lstCurrent.SelectedIndex < 0) return;

            var task = currentDownloads[lstCurrent.SelectedIndex];
            task.Stop();
            currentDownloads.Remove(task);
            UpdateLists();
        }

        private void BtnSearch_Click(object sender, EventArgs e)
        {
            string tag = txtSearchTag.Text.Trim().ToLower();
            lstSearchResults.Items.Clear();

            if (string.IsNullOrWhiteSpace(tag)) return;

            var results = successfulDownloads
                .Where(h => h.Tags.ToLower().Contains(tag))
                .ToList();

            foreach (var res in results)
            {
                lstSearchResults.Items.Add($"{res.FileName}  →  {res.Path}");
            }
        }

        private void BtnRename_Click(object sender, EventArgs e)
        {
            if (lstSuccessful.SelectedIndex < 0) return;

            var hist = successfulDownloads[lstSuccessful.SelectedIndex];
            string newName = Microsoft.VisualBasic.Interaction.InputBox(
                "Новое имя файла:", "Переименование", hist.FileName);

            if (string.IsNullOrWhiteSpace(newName)) return;

            try
            {
                string dir = Path.GetDirectoryName(hist.Path);
                string newPath = Path.Combine(dir, newName);

                File.Move(hist.Path, newPath);
                hist.FileName = newName;
                hist.Path = newPath;

                UpdateDatabase(hist);
                UpdateLists();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось переименовать:\n{ex.Message}", "Ошибка");
            }
        }

        private void BtnMove_Click(object sender, EventArgs e)
        {
            if (lstSuccessful.SelectedIndex < 0) return;

            var hist = successfulDownloads[lstSuccessful.SelectedIndex];

            using (var fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    string newPath = Path.Combine(fbd.SelectedPath, hist.FileName);
                    File.Move(hist.Path, newPath);
                    hist.Path = newPath;

                    UpdateDatabase(hist);
                    UpdateLists();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось переместить:\n{ex.Message}", "Ошибка");
                }
            }
        }

        private void BtnDeleteFile_Click(object sender, EventArgs e)
        {
            if (lstSuccessful.SelectedIndex < 0) return;

            var hist = successfulDownloads[lstSuccessful.SelectedIndex];

            if (MessageBox.Show($"Удалить файл\n{hist.FileName}?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                File.Delete(hist.Path);
                successfulDownloads.Remove(hist);
                DeleteFromDatabase(hist);
                UpdateLists();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось удалить:\n{ex.Message}", "Ошибка");
            }
        }

        private void UpdateLists()
        {
            lstCurrent.Items.Clear();
            foreach (var d in currentDownloads)
            {
                lstCurrent.Items.Add($"{d.Url} → {Path.GetFileName(d.SavePath)}  (потоков: {d.ThreadCount})");
            }

            lstSuccessful.Items.Clear();
            foreach (var h in successfulDownloads)
            {
                lstSuccessful.Items.Add($"{h.FileName}  →  {h.Path}");
            }

            lstFailed.Items.Clear();
            foreach (var h in failedDownloads)
            {
                lstFailed.Items.Add($"{h.FileName}  →  {h.Path}");
            }
        }

        private void AddToHistory(DownloadTask task, string status)
        {
            var hist = new DownloadHistory
            {
                FileName = Path.GetFileName(task.SavePath),
                Path = task.SavePath,
                Tags = string.Join(", ", task.Tags),
                Date = DateTime.Now
            };

            using (var conn = new SQLiteConnection(dbConnectionString))
            {
                conn.Open();
                string sql = @"INSERT INTO Downloads (FileName, Path, Tags, Status, Date)
                               VALUES (@fn, @p, @t, @s, @d);";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@fn", hist.FileName);
                    cmd.Parameters.AddWithValue("@p", hist.Path);
                    cmd.Parameters.AddWithValue("@t", hist.Tags);
                    cmd.Parameters.AddWithValue("@s", status);
                    cmd.Parameters.AddWithValue("@d", hist.Date);
                    cmd.ExecuteNonQuery();
                }
            }

            if (status == "Success")
                successfulDownloads.Add(hist);
            else
                failedDownloads.Add(hist);

            UpdateLists();
        }

        private void UpdateDatabase(DownloadHistory hist)
        {
            using (var conn = new SQLiteConnection(dbConnectionString))
            {
                conn.Open();
                string sql = "UPDATE Downloads SET FileName = @fn, Path = @p WHERE Path = @oldp;";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@fn", hist.FileName);
                    cmd.Parameters.AddWithValue("@p", hist.Path);
                    cmd.Parameters.AddWithValue("@oldp", hist.Path);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private void DeleteFromDatabase(DownloadHistory hist)
        {
            using (var conn = new SQLiteConnection(dbConnectionString))
            {
                conn.Open();
                string sql = "DELETE FROM Downloads WHERE Path = @p;";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@p", hist.Path);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public class DownloadTask
        {
            public string Url { get; }
            public string SavePath { get; }
            public int ThreadCount { get; }
            public List<string> Tags { get; set; } = new List<string>();

            private CancellationTokenSource cts = new CancellationTokenSource();
            private PauseTokenSource pauseSource = new PauseTokenSource();
            private Task runningTask;

            public DownloadTask(string url, string savePath, int threadCount)
            {
                Url = url;
                SavePath = savePath;
                ThreadCount = Math.Max(1, threadCount);
            }

            public void Start(MainForm form)
            {
                runningTask = Task.Run(() => DownloadAsync(form), cts.Token);
            }

            private async Task DownloadAsync(MainForm form)
            {
                try
                {
                    using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

                    var head = await client.GetAsync(Url, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                    head.EnsureSuccessStatusCode();

                    long? totalLength = head.Content.Headers.ContentLength;
                    bool supportsRanges = head.Headers.AcceptRanges?.Contains("bytes") == true;

                    string dir = Path.GetDirectoryName(SavePath);
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                    if (!totalLength.HasValue || !supportsRanges || ThreadCount == 1)
                    {
                        using var stream = await head.Content.ReadAsStreamAsync();
                        using var fs = new FileStream(SavePath, FileMode.Create, FileAccess.Write, FileShare.None);
                        await stream.CopyToAsync(fs, 81920, cts.Token);
                    }
                    else
                    {
                        long length = totalLength.Value;
                        long partSize = length / ThreadCount;

                        var tasks = new List<Task>();

                        for (int i = 0; i < ThreadCount; i++)
                        {
                            long start = i * partSize;
                            long end = (i == ThreadCount - 1) ? length - 1 : start + partSize - 1;

                            int partIndex = i;
                            tasks.Add(Task.Run(async () =>
                            {
                                await DownloadPartAsync(client, start, end, partIndex);
                            }, cts.Token));
                        }

                        await Task.WhenAll(tasks);

                        using var output = new FileStream(SavePath, FileMode.Create, FileAccess.Write);
                        for (int i = 0; i < ThreadCount; i++)
                        {
                            string partPath = SavePath + $".part{i}";
                            if (File.Exists(partPath))
                            {
                                using var input = new FileStream(partPath, FileMode.Open, FileAccess.Read);
                                await input.CopyToAsync(output);
                                File.Delete(partPath);
                            }
                        }
                    }

                    form.Invoke(new Action(() =>
                    {
                        form.currentDownloads.Remove(this);
                        form.AddToHistory(this, "Success");
                    }));
                }
                catch (Exception)
                {
                    form.Invoke(new Action(() =>
                    {
                        form.currentDownloads.Remove(this);
                        form.AddToHistory(this, "Failed");
                    }));
                }
            }

            private async Task DownloadPartAsync(HttpClient client, long start, long end, int partIndex)
            {
                var req = new HttpRequestMessage(HttpMethod.Get, Url);
                req.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(start, end);

                using var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                resp.EnsureSuccessStatusCode();

                string partPath = SavePath + $".part{partIndex}";

                using var stream = await resp.Content.ReadAsStreamAsync();
                using var fs = new FileStream(partPath, FileMode.Create, FileAccess.Write);

                byte[] buffer = new byte[81920];
                int read;
                while ((read = await stream.ReadAsync(buffer, 0, buffer.Length, cts.Token)) > 0)
                {
                    if (pauseSource.IsPaused)
                    {
                        await Task.Delay(200, cts.Token);
                        continue;
                    }
                    await fs.WriteAsync(buffer, 0, read, cts.Token);
                }
            }

            public void Pause() => pauseSource.IsPaused = true;
            public void Resume() => pauseSource.IsPaused = false;
            public void Stop() => cts.Cancel();
        }

        public class DownloadHistory
        {
            public string FileName { get; set; }
            public string Path { get; set; }
            public string Tags { get; set; }
            public DateTime Date { get; set; }
        }

        public class PauseTokenSource
        {
            public bool IsPaused { get; set; } = false;
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.ClientSize = new System.Drawing.Size(553, 413);
            this.Name = "MainForm";
            this.ResumeLayout(false);

        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}