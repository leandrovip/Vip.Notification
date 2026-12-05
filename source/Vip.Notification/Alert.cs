using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Vip.Notification
{
    public class Alert
    {
        #region Properties

        private static readonly int IntervalDefault = 1850;

        #endregion

        #region Success

        public static void ShowSuccess(string message)
        {
            ShowSuccess(message, IntervalDefault);
        }

        public static void ShowSuccess(string message, int interval)
        {
            Show(message, AlertType.Sucess, interval);
        }

        #endregion

        #region Information

        public static void ShowInformation(string message)
        {
            ShowInformation(message, IntervalDefault);
        }

        public static void ShowInformation(string message, int interval)
        {
            Show(message, AlertType.Information, interval);
        }

        #endregion

        #region Warning

        public static void ShowWarning(string message)
        {
            ShowWarning(message, IntervalDefault);
        }

        public static void ShowWarning(string message, int interval)
        {
            Show(message, AlertType.Warning, interval);
        }

        #endregion

        #region Error

        public static void ShowError(string message)
        {
            ShowError(message, IntervalDefault);
        }

        public static void ShowError(string message, int interval)
        {
            Show(message, AlertType.Error, interval);
        }

        #endregion

        #region Custom

        public static void ShowCustom(string message, Image image = null, Color color = default)
        {
            ShowCustom(message, IntervalDefault, image, color);
        }

        public static void ShowCustom(string message, int interval, Image image = null, Color color = default)
        {
            Show(message, AlertType.Custom, interval, image, color == default ? Color.FromArgb(83, 92, 104) : color);
        }

        #endregion

        #region Methods

        private static void Show(string message, AlertType alertType, int interval, Image image = null, Color color = default)
        {
            if (interval <= 0) interval = IntervalDefault;

            // Marshal to the UI thread when called from another thread.
            var uiForm = Application.OpenForms.Cast<Form>()
                .FirstOrDefault(f => !(f is frmAlert) && f.IsHandleCreated && !f.IsDisposed);

            if (uiForm != null && uiForm.InvokeRequired)
            {
                uiForm.BeginInvoke(new Action(() => Show(message, alertType, interval, image, color)));
                return;
            }

            var frm = new frmAlert();
            frm.ShowAlert(message, alertType, interval, image, color);
        }

        #endregion
    }
}