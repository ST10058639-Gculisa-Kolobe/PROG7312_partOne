using System.Windows.Forms;

namespace GovernmentServices
{
    internal partial class PageTwo : PageBase
    {
        public PageTwo() : base("Local Events and Announcements")
        {
            var body = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Local Events and Announcements",
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            };
            Controls.Add(body);

            BackRequested += () => { };
        }
    }
}
