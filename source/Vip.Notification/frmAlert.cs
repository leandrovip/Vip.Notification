using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Vip.Notification.Properties;

namespace Vip.Notification
{
    public partial class frmAlert : Form
    {
        #region Properties

        private AlertAction _action;
        private int _interval;
        private int positionX;
        private int positionY;
        private bool _ownsLogoImage;
        protected override bool ShowWithoutActivation => true;

        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WM_MOUSEACTIVATE = 0x0021;
        private const int MA_NOACTIVATE = 3;

        // TopMost activates the window even with ShowWithoutActivation. While active, the alert becomes the owner
        // of ownerless windows (MessageBox, ShowDialog), which then close together when the alert times out.
        protected override CreateParams CreateParams
        {
            get
            {
                var createParams = base.CreateParams;
                createParams.ExStyle |= WS_EX_TOPMOST | WS_EX_NOACTIVATE;
                return createParams;
            }
        }

        #endregion

        #region Constructor

        public frmAlert()
        {
            InitializeComponent();
        }

        #endregion

        #region Events

        protected override void WndProc(ref Message m)
        {
            // The click is still delivered (and closes the alert), but does not activate the window.
            if (m.Msg == WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr) MA_NOACTIVATE;
                return;
            }

            base.WndProc(ref m);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            // Each Resources access creates a new Bitmap and PictureBox does not dispose its Image.
            // A custom image supplied by the caller belongs to the caller and must not be disposed.
            ptbClose.Image?.Dispose();
            ptbClose.Image = null;

            if (_ownsLogoImage) ptbLogo.Image?.Dispose();
            ptbLogo.Image = null;

            base.OnFormClosed(e);
        }

        private void CloseAlert_Click(object sender, EventArgs e)
        {
            timer.Interval = 1;
            _action = AlertAction.Close;
        }

        private void timer_Tick(object sender, EventArgs e)
        {
            switch (_action)
            {
                case AlertAction.Start:
                    timer.Interval = 1;
                    Opacity += 0.1;

                    if (positionX < Location.X) Left--;
                    else if (Opacity >= 1.0) _action = AlertAction.Wait;

                    break;
                case AlertAction.Wait:
                    timer.Interval = _interval;
                    _action = AlertAction.Close;
                    break;
                case AlertAction.Close:
                    timer.Interval = 1;
                    Opacity -= 0.1;
                    Left -= 3;
                    if (Opacity <= 0.0) Close();
                    break;
            }
        }

        #endregion

        #region Methods

        internal void ShowAlert(string message, AlertType alertType, int interval, Image image = null, Color color = default)
        {
            Opacity = 0.0;
            StartPosition = FormStartPosition.Manual;

            if (!SetPosition())
            {
                CloseOldestAlert();
                SetPosition();
            }

            // Dispose the default image set by the designer (it is owned by this form).
            ptbLogo.Image?.Dispose();
            _ownsLogoImage = !(alertType == AlertType.Custom && image != null);

            switch (alertType)
            {
                case AlertType.Sucess:
                    ptbLogo.Image = Resources.sucess48px;
                    BackColor = Color.SeaGreen;
                    break;
                case AlertType.Information:
                    ptbLogo.Image = Resources.information48px;
                    BackColor = Color.RoyalBlue;
                    break;
                case AlertType.Warning:
                    ptbLogo.Image = Resources.warning48px;
                    BackColor = Color.FromArgb(230, 126, 34);
                    break;
                case AlertType.Error:
                    ptbLogo.Image = Resources.error48px;
                    BackColor = Color.FromArgb(231, 76, 60);
                    break;
                case AlertType.Custom:
                    ptbLogo.Image = image ?? Resources.information48px;
                    BackColor = color;
                    break;
            }

            lblMessage.Text = message;
            _interval = interval;
            _action = AlertAction.Start;
            timer.Interval = 1;
            timer.Start();

            Show();
        }

        private bool SetPosition()
        {
            var workingArea = Screen.PrimaryScreen.WorkingArea;
            var found = false;

            for (int i = 1; i < 10; i++)
            {
                var formName = "alert" + i;

                if (Application.OpenForms[formName] == null)
                {
                    Name = formName;
                    positionX = workingArea.Right - Width + 15;
                    positionY = workingArea.Bottom - Height * i - 5 * i;
                    Location = new Point(positionX, positionY);
                    found = true;
                    break;
                }
            }

            positionX = workingArea.Right - Width - 5;
            return found;
        }

        private void CloseOldestAlert()
        {
            // Materialize the form before closing it: Close() modifies Application.OpenForms.
            var oldest = Application.OpenForms.OfType<frmAlert>().FirstOrDefault(f => f != this);
            oldest?.Close();
        }

        #endregion
    }
}