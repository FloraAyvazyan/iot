using System;
using System.Windows.Forms;
using iot.Utilities;
using iot.Services;

namespace iot.Forms
{
    public partial class MainDashboardForm : Form
    {
        private const int WM_DEVICECHANGE = 0x0219;
        public event Action? OnConnectionLost;
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            // USB მოწყობილობა ჩაერთო ან ამოიღეს
            if (m.Msg == WM_DEVICECHANGE && IsHandleCreated)
                BeginInvoke(new Action(CheckConnectionAlive));
        }
        private string _connectedPort = "";
        public MainDashboardForm()
        {
            InitializeComponent();

        }

        private void MainDashboardForm_Load(object sender, EventArgs e)
        {
            // Countdown-ის ივენთების მიბმა
            AppServices.Countdown.OnTick += Countdown_OnTick;
            AppServices.Countdown.OnFinished += Countdown_OnFinished;

            // ენის გამოყენება და ღილაკების (EN/GE) დამატება
            ApplyLanguage();
            LanguageUIHelper.AttachLanguageButtons(this, ApplyLanguage);

            UpdateUI();
            ApplyTheme();
            uiTimer.Start();

            AppServices.Serial.OnPersonDetected += Serial_OnPersonDetected;
            cmbPorts.Items.AddRange(SerialSensorService.GetPorts());
            if (cmbPorts.Items.Count > 0) cmbPorts.SelectedIndex = 0;
        }
        private void btnConnect_Click(object sender, EventArgs e)
        {
            if (AppServices.Serial.IsConnected)
            {
                AppServices.Serial.Disconnect();
                UpdateConnectionLabel();
                return;
            }

            if (cmbPorts.SelectedItem == null)
            {
                UpdateConnectionLabel(LanguageService.T("აირჩიეთ პორტი", "Select a port"));
                return;
            }

            string port = cmbPorts.SelectedItem.ToString()!;
            if (AppServices.Serial.Connect(port))
            {
                _connectedPort = port;
                UpdateConnectionLabel();
            }
            else
            {
                UpdateConnectionLabel(LanguageService.T("დაკავშირება ვერ მოხერხდა", "Connection failed"));
            }
        }
        private void UpdateConnectionLabel(string? failedMessage = null)
        {
            if (AppServices.Serial.IsConnected)
            {
                lblConnection.Text = LanguageService.T("დაკავშირებულია: ", "Connected: ") + _connectedPort;
                lblConnection.ForeColor = System.Drawing.Color.FromArgb(46, 204, 113);   // მწვანე
                btnConnect.Text = LanguageService.T("გათიშვა", "Disconnect");
            }
            else
            {
                lblConnection.Text = failedMessage ?? LanguageService.T("არ არის დაკავშირებული", "Not connected");
                lblConnection.ForeColor = System.Drawing.Color.FromArgb(231, 76, 60);    // წითელი
                btnConnect.Text = LanguageService.T("დაკავშირება", "Connect");
            }
        }
        private void CheckConnectionAlive()
        {
            if (!AppServices.Serial.IsConnected) return;
            if (AppServices.Serial.IsAlive()) return;   // ისევ ცოცხალია

            AppServices.Serial.Disconnect();
            UpdateConnectionLabel(LanguageService.T("არ მოხდა დაკავშირება", "Not connected"));

            cmbPorts.Items.Clear();
            cmbPorts.Items.AddRange(SerialSensorService.GetPorts());
            if (cmbPorts.Items.Count > 0) cmbPorts.SelectedIndex = 0;
        }
        private void HandlePersonDetected()
        {
            AppServices.Countdown.StopCountdown();
            AppServices.Sensor.DetectPerson();
            AppServices.Light.TurnOnLight();
            AppServices.Serial.Send("LIGHT_ON");

            var user = AppServices.Auth.CurrentUser?.Username;
            AppServices.History.Add("PersonDetected", "", user);
            AppServices.History.Add("LightOn", "", user);

            lblCountdown.Text = LanguageService.T("უკუთვლა: --", "Countdown: --");
            UpdateUI();
        }

        private void HandleNoPerson()
        {
            AppServices.Sensor.NoPersonDetected();
            AppServices.History.Add("NoPerson",
                LanguageService.T("ადამიანი მიატოვა ოთახი", "Person left the room"),
                AppServices.Auth.CurrentUser?.Username);

            int seconds = AppServices.Settings.Current.CountdownSeconds;
            if (seconds <= 0) seconds = 30;
            AppServices.Countdown.StartCountdown(seconds);

            UpdateUI();
        }

        private void btnPersonDetected_Click(object sender, EventArgs e) => HandlePersonDetected();
        private void btnNoPerson_Click(object sender, EventArgs e) => HandleNoPerson();
        // სენსორიდან მოსული სიგნალი მოდის სხვა thread-იდან, ამიტომ Invoke აუცილებელია
        private void Serial_OnPersonDetected(bool present)
        {
            if (InvokeRequired) { Invoke(new Action(() => Serial_OnPersonDetected(present))); return; }

            if (present) HandlePersonDetected();
            else HandleNoPerson();
        }
        // ⬇️ აი ეს მეთოდი აკლდა! ⬇️
        private void ApplyLanguage()
        {
            this.Text = LanguageService.T("ჭკვიანი ოთახი - პანელი", "Smart Room - Dashboard");

            // GroupBox-ის სათაური (შეცვალე groupBox1 შენი სახელით)
            groupBox1.Text = LanguageService.T("ოთახის სტატუსი", "Room Status");

            // სტატუსების სათაურები (შეცვალე lblOccupancyTitle და lblLightTitle შენი სახელებით)
            lblOccupancyTitle.Text = LanguageService.T("დაკავებულობა:", "Occupancy:");
            lblLightTitle.Text = LanguageService.T("შუქი:", "Light:");

            // ღილაკები
            btnPersonDetected.Text = LanguageService.T("ადამიანია", "Person Detected");
            btnNoPerson.Text = LanguageService.T("ცარიელია", "No Person");
            btnSettings.Text = LanguageService.T("პარამეტრები", "Settings");
            btnHistory.Text = LanguageService.T("ისტორია", "History");
            btnLogs.Text = LanguageService.T("ლოგები", "Logs");
            btnLogout.Text = LanguageService.T("გასვლა", "Logout");

            if (btnDarkMode.Text.Contains("Dark") || btnDarkMode.Text.Contains("მუქი"))
                btnDarkMode.Text = LanguageService.T("🌙 მუქი რეჟიმი", "🌙 Dark Mode");
            else
                btnDarkMode.Text = LanguageService.T("☀️ ნათელი რეჟიმი", "☀️ Light Mode");
            // კავშირის სტატუსი და ღილაკი (ტექსტიც და ფერიც)
            UpdateConnectionLabel();

            // უკუთვლის მოსვენების ტექსტი
            if (!AppServices.Countdown.IsActive)
                lblCountdown.Text = LanguageService.T("უკუთვლა: --", "Countdown: --");

            // "ბოლო დაფიქსირება" მანამ, სანამ სენსორმა ჯერ არაფერი დააფიქსირა
            if (!AppServices.Sensor.LastDetectionTime.HasValue)
                lblLastDetection.Text = LanguageService.T("ბოლო დაფიქსირება: --:--:--", "Last Detection: --:--:--");
            UpdateUI(); // სტატუსების განახლება
        }

        // ტაიმერი: ყოველ წამს ახლდება დრო და Countdown
        private void uiTimer_Tick(object sender, EventArgs e)
        {
            CheckConnectionAlive();
            lblCurrentTime.Text = LanguageService.T("დრო: ", "Time: ") + DateTime.Now.ToString("HH:mm:ss");

            // თუ უკუთვლა აქტიურია, ვამცირებთ დროს
            if (AppServices.Countdown.IsActive)
            {
                AppServices.Countdown.Update();
            }
        }
 

        private void Countdown_OnTick(int remainingSeconds, int totalSeconds)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => Countdown_OnTick(remainingSeconds, totalSeconds)));
                return;
            }

            lblCountdown.Text = LanguageService.T($"უკუთვლა: {remainingSeconds}წმ", $"Countdown: {remainingSeconds}s");

            progressBarCountdown.Maximum = totalSeconds;
            progressBarCountdown.Value = remainingSeconds;
        }

        private void Countdown_OnFinished()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => Countdown_OnFinished()));
                return;
            }

            AppServices.Light.TurnOffLight();
            AppServices.Serial.Send("LIGHT_OFF");
            AppServices.History.Add("LightOff", LanguageService.T("უკუთვლის დასრულების შემდეგ შუქი გამოირთო", "Light turned off after countdown"), AppServices.Auth.CurrentUser?.Username);

            lblCountdown.Text = LanguageService.T("უკუთვლა: --", "Countdown: --");
            progressBarCountdown.Value = 0;

            UpdateUI();
        }

        // UI-ს განახლების დამხმარე მეთოდი
        private void UpdateUI()
        {
            bool night = AppServices.Sensor.IsPersonDetected;
            var settings = AppServices.Settings.Current;
            if (settings.IsDarkMode != night)
            {
                settings.IsDarkMode = night;
                AppServices.Settings.Save(settings);
            }
            ApplyTheme();
            // ოთახის სტატუსი
            if (AppServices.Sensor.IsPersonDetected)
            {
                // სენსორი აქტიურია = ღამე (წითელი)
                lblRoomStatus.Text = LanguageService.T("ღამე", "Night");
                lblRoomStatus.ForeColor = System.Drawing.Color.Red;

                btnPersonDetected.BackColor = System.Drawing.Color.FromArgb(192, 57, 43); // მუქი წითელი
                btnPersonDetected.Font = new System.Drawing.Font(btnPersonDetected.Font, System.Drawing.FontStyle.Bold);

                btnNoPerson.BackColor = System.Drawing.Color.FromArgb(189, 195, 199); // ნაცრისფერი
                btnNoPerson.Font = new System.Drawing.Font(btnNoPerson.Font, System.Drawing.FontStyle.Regular);
            }
            else
            {
                // სენსორი არააქტიურია = დღე (მწვანე)
                lblRoomStatus.Text = LanguageService.T("დღე", "Day");
                lblRoomStatus.ForeColor = System.Drawing.Color.Green;

                btnNoPerson.BackColor = System.Drawing.Color.FromArgb(39, 174, 96); // მუქი მწვანე
                btnNoPerson.Font = new System.Drawing.Font(btnNoPerson.Font, System.Drawing.FontStyle.Bold);

                btnPersonDetected.BackColor = System.Drawing.Color.FromArgb(189, 195, 199); // ნაცრისფერი
                btnPersonDetected.Font = new System.Drawing.Font(btnPersonDetected.Font, System.Drawing.FontStyle.Regular);
            }

            // შუქის სტატუსი
            if (AppServices.Light.IsLightOn)
            {
                lblLightStatus.Text = LanguageService.T("ჩართულია", "ON");
                lblLightStatus.ForeColor = System.Drawing.Color.Gold;
            }
            else
            {
                lblLightStatus.Text = LanguageService.T("გამორთულია", "OFF");
                lblLightStatus.ForeColor = System.Drawing.Color.Gray;
            }

            // ბოლო დაფიქსირების დრო
            if (AppServices.Sensor.LastDetectionTime.HasValue)
            {
                lblLastDetection.Text = LanguageService.T("ბოლო დაფიქსირება: ", "Last Detection: ") + AppServices.Sensor.LastDetectionTime.Value.ToString("HH:mm:ss");
            }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            AppServices.Auth.Logout();
            var loginForm = new LoginForm();
            loginForm.Show();
            this.Close();
        }

        private void btnSettings_Click(object sender, EventArgs e)
        {
            var settingsForm = new SettingsForm();
            settingsForm.ShowDialog(this);
        }

        private void btnHistory_Click(object sender, EventArgs e)
        {
            var historyForm = new HistoryForm();
            historyForm.ShowDialog(this);
        }

        private void btnLogs_Click(object sender, EventArgs e)
        {
            var logsForm = new LogsForm();
            logsForm.ShowDialog(this);
        }

        private void MainDashboardForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            AppServices.Serial.Disconnect();
            Application.Exit();
        }

        private void btnDarkMode_Click(object sender, EventArgs e)
        {
            var settings = AppServices.Settings.Current;
            settings.IsDarkMode = !settings.IsDarkMode;
            AppServices.Settings.Save(settings);

            ApplyTheme();
        }

        private void ApplyTheme()
        {
            bool isDark = AppServices.Settings.Current.IsDarkMode;

            if (isDark)
            {
                this.BackColor = System.Drawing.Color.FromArgb(30, 30, 30);
                foreach (Control ctrl in this.Controls)
                {
                    if (ctrl is GroupBox || ctrl is Panel)
                    {
                        ctrl.BackColor = System.Drawing.Color.FromArgb(45, 45, 48);
                        ctrl.ForeColor = System.Drawing.Color.White;
                    }
                    else if (ctrl is Label && ctrl.Name != "lblRoomStatus" && ctrl.Name != "lblLightStatus")
                    {
                        ctrl.ForeColor = System.Drawing.Color.White;
                    }
                    else if (ctrl is Button btn && btn != btnPersonDetected && btn != btnNoPerson)
                    {
                        btn.BackColor = System.Drawing.Color.FromArgb(63, 63, 70);
                        btn.ForeColor = System.Drawing.Color.White;
                    }
                }
                // ენის შენარჩუნება თემის შეცვლისას
                btnDarkMode.Text = LanguageService.T("☀️ ნათელი რეჟიმი", "☀️ Light Mode");
            }
            else
            {
                this.BackColor = System.Drawing.Color.FromArgb(236, 240, 241);
                foreach (Control ctrl in this.Controls)
                {
                    if (ctrl is GroupBox || ctrl is Panel)
                    {
                        ctrl.BackColor = System.Drawing.Color.White;
                        ctrl.ForeColor = System.Drawing.Color.Black;
                    }
                    else if (ctrl is Label && ctrl.Name != "lblRoomStatus" && ctrl.Name != "lblLightStatus")
                    {
                        ctrl.ForeColor = System.Drawing.Color.Black;
                    }
                    else if (ctrl is Button btn && btn != btnPersonDetected && btn != btnNoPerson)
                    {
                        btn.BackColor = System.Drawing.Color.FromArgb(52, 152, 219);
                        btn.ForeColor = System.Drawing.Color.White;
                    }
                }
                btnDarkMode.Text = LanguageService.T("🌙 მუქი რეჟიმი", "🌙 Dark Mode");
            }
        }

        // ⬇️ ეს ივენთი უნდა იყოს მიბმული ფორმის Resize-ზე (Designer-ში)
        private void MainDashboardForm_Resize(object sender, EventArgs e)
        {
        }
    }
}
